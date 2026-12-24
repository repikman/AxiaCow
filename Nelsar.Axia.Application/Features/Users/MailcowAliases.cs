using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Application.Resources;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Exceptions;
using Nelsar.Axia.Domain.Repositories;
using Nelsar.Axia.Domain.ValueObjects;

namespace Nelsar.Axia.Application.Features.Users;

/// <summary>
/// Aliases whose only destination is this mailbox. An alias that also delivers elsewhere is
/// left alone: deleting it would take mail away from the other recipients.
/// </summary>
internal sealed class MailcowAliases
{
    private readonly IMailcowSettingsRepository _settings;
    private readonly IEncryptionService _encryption;
    private readonly IMailcowClient _client;

    public MailcowAliases(
        IMailcowSettingsRepository settings,
        IEncryptionService encryption,
        IMailcowClient client)
    {
        _settings = settings;
        _encryption = encryption;
        _client = client;
    }

    public async Task<UserMailcowAliasesDto> ReadAsync(string? mailbox, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mailbox))
            return new UserMailcowAliasesDto(false, null, [], ApplicationMessages.MailcowAliasesNeedMailbox());

        try
        {
            var connection = await TryConnectionAsync(cancellationToken);
            if (connection is null)
                return new UserMailcowAliasesDto(false, mailbox, [], ApplicationMessages.MailcowConnectionDisabled());

            var aliases = await ListOwnedAsync(connection, mailbox, cancellationToken);
            return new UserMailcowAliasesDto(true, mailbox, [.. aliases.Select(alias => alias.Address)], null);
        }
        catch (DomainValidationException ex)
        {
            return new UserMailcowAliasesDto(false, mailbox, [], ex.Message);
        }
    }

    public async Task SyncAsync(string? mailbox, IReadOnlyList<string> desired, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(mailbox))
            throw new DomainValidationException(ApplicationMessages.MailcowAliasesNeedMailbox());

        var connection = await TryConnectionAsync(cancellationToken)
            ?? throw new DomainValidationException(ApplicationMessages.MailcowConnectionDisabled());

        var normalizedMailbox = Email.Create(mailbox).Value;
        var wanted = NormalizeDesired(desired, normalizedMailbox);
        var current = await ListOwnedAsync(connection, normalizedMailbox, cancellationToken);

        var currentByAddress = current.ToDictionary(alias => alias.Address, StringComparer.OrdinalIgnoreCase);

        var toDelete = current
            .Where(alias => !wanted.Contains(alias.Address))
            .Select(alias => alias.Id)
            .ToList();

        if (toDelete.Count > 0)
        {
            await _client.DeleteAliasesAsync(
                connection.BaseUrl, connection.ApiKey, connection.SkipTlsVerify, connection.TimeoutSeconds,
                toDelete, cancellationToken);
        }

        foreach (var address in wanted.Where(address => !currentByAddress.ContainsKey(address)))
        {
            await _client.AddAliasAsync(
                connection.BaseUrl, connection.ApiKey, connection.SkipTlsVerify, connection.TimeoutSeconds,
                address, normalizedMailbox, cancellationToken);
        }
    }

    private async Task<IReadOnlyList<MailcowAlias>> ListOwnedAsync(
        Connection connection,
        string mailbox,
        CancellationToken cancellationToken)
    {
        var all = await _client.ListAliasesAsync(
            connection.BaseUrl, connection.ApiKey, connection.SkipTlsVerify, connection.TimeoutSeconds,
            cancellationToken);

        return all
            .Where(alias => IsOwnedBy(alias, mailbox))
            .OrderBy(alias => alias.Address, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool IsOwnedBy(MailcowAlias alias, string mailbox)
    {
        if (alias.Address.StartsWith('@'))
            return false;

        var destinations = alias.Goto
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return destinations.Length == 1
            && string.Equals(destinations[0], mailbox, StringComparison.OrdinalIgnoreCase);
    }

    private static HashSet<string> NormalizeDesired(IReadOnlyList<string> desired, string mailbox)
    {
        var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in desired)
        {
            if (string.IsNullOrWhiteSpace(raw))
                continue;

            var address = Email.Create(raw).Value;
            if (string.Equals(address, mailbox, StringComparison.OrdinalIgnoreCase))
                throw new DomainValidationException(ApplicationMessages.MailcowAliasIsMailbox());

            wanted.Add(address);
        }

        return wanted;
    }

    private async Task<Connection?> TryConnectionAsync(CancellationToken cancellationToken)
    {
        var settings = await _settings.GetAsync(cancellationToken) ?? MailcowSettings.CreateEmpty();
        if (!settings.Enabled || string.IsNullOrWhiteSpace(settings.BaseUrl) || settings.EncryptedApiKey.IsEmpty)
            return null;

        try
        {
            return new Connection(
                settings.BaseUrl,
                _encryption.Decrypt(settings.EncryptedApiKey.Reveal()),
                settings.SkipTlsVerify,
                settings.TimeoutSeconds);
        }
        catch (Exception)
        {
            throw new DomainValidationException(ApplicationMessages.MailcowAliasUnreachable());
        }
    }

    private sealed record Connection(string BaseUrl, string ApiKey, bool SkipTlsVerify, int TimeoutSeconds);
}
