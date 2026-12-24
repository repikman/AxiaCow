using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Application.Resources;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Exceptions;
using Nelsar.Axia.Domain.Repositories;

namespace Nelsar.Axia.Application.Features.Users;

/// <summary>
/// Asks Mailcow to import LDAP accounts now, then waits until the new mailbox exists.
/// Mailcow's own API only queues the run; the cron starts it within a minute.
/// </summary>
internal sealed class MailcowLdapSync
{
    internal static readonly TimeSpan MailboxWait = TimeSpan.FromSeconds(90);
    internal static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    private readonly IMailcowSettingsRepository _settings;
    private readonly IEncryptionService _encryption;
    private readonly IMailcowClient _client;

    public MailcowLdapSync(
        IMailcowSettingsRepository settings,
        IEncryptionService encryption,
        IMailcowClient client)
    {
        _settings = settings;
        _encryption = encryption;
        _client = client;
    }

    public async Task<MailcowSyncAvailabilityDto> AvailabilityAsync(CancellationToken cancellationToken)
    {
        try
        {
            var connection = await TryConnectionAsync(cancellationToken);
            if (connection is null)
                return new MailcowSyncAvailabilityDto(false, ApplicationMessages.MailcowConnectionDisabled());

            return new MailcowSyncAvailabilityDto(true, null);
        }
        catch (DomainValidationException ex)
        {
            return new MailcowSyncAvailabilityDto(false, ex.Message);
        }
    }

    public async Task EnsureReadyAsync(CancellationToken cancellationToken)
    {
        _ = await RequireConnectionAsync(cancellationToken);
    }

    public async Task SyncAndWaitForMailboxAsync(string mailbox, CancellationToken cancellationToken)
    {
        var connection = await RequireConnectionAsync(cancellationToken);

        await _client.RequestIdentitySyncAsync(
            connection.BaseUrl, connection.ApiKey, connection.SkipTlsVerify, connection.TimeoutSeconds,
            cancellationToken);

        var deadline = DateTime.UtcNow + MailboxWait;
        while (DateTime.UtcNow < deadline)
        {
            if (await _client.MailboxExistsAsync(
                    connection.BaseUrl, connection.ApiKey, connection.SkipTlsVerify, connection.TimeoutSeconds,
                    mailbox, cancellationToken))
                return;

            await Task.Delay(PollInterval, cancellationToken);
        }

        throw new DomainValidationException(ApplicationMessages.MailcowMailboxDidNotAppear());
    }

    private async Task<Connection> RequireConnectionAsync(CancellationToken cancellationToken) =>
        await TryConnectionAsync(cancellationToken)
        ?? throw new DomainValidationException(ApplicationMessages.MailcowConnectionDisabled());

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
            throw new DomainValidationException(ApplicationMessages.MailcowSyncUnreachable());
        }
    }

    private sealed record Connection(string BaseUrl, string ApiKey, bool SkipTlsVerify, int TimeoutSeconds);
}
