using FluentValidation;
using MediatR;
using Nelsar.Axia.Application.Common.Auditing;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Repositories;
using Nelsar.Axia.Domain.ValueObjects;

using Nelsar.Axia.Application.Features.Mailcow;

namespace Nelsar.Axia.Application.Features.Mailcow.Commands;

internal sealed record UpdateMailcowSettingsCommand(
    string? BaseUrl,
    string? ApiKey,
    bool SkipTlsVerify,
    int TimeoutSeconds,
    bool Enabled) : IRequest<MailcowSettingsDto>, IRequirePermission, IAuditedCommand
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.MailcowManage;

    /// <inheritdoc />
    public string AuditTarget => "mailcow";

    /// <inheritdoc />
    public string? AuditDescription =>
        $"url={BaseUrl}, skipTls={SkipTlsVerify}, timeout={TimeoutSeconds}s, enabled={Enabled}"
        + (string.IsNullOrEmpty(ApiKey) ? string.Empty : ", api key changed");
}

internal sealed class UpdateMailcowSettingsCommandValidator : AbstractValidator<UpdateMailcowSettingsCommand>
{
    public UpdateMailcowSettingsCommandValidator()
    {
        RuleFor(c => c.TimeoutSeconds)
            .InclusiveBetween(MailcowSettings.MinimumTimeoutSeconds, MailcowSettings.MaximumTimeoutSeconds);
        RuleFor(c => c.BaseUrl).MaximumLength(MailcowSettings.MaximumBaseUrlLength);
        RuleFor(c => c.ApiKey).MaximumLength(MailcowSettings.MaximumApiKeyLength);
    }
}

internal sealed class UpdateMailcowSettingsCommandHandler
    : IRequestHandler<UpdateMailcowSettingsCommand, MailcowSettingsDto>
{
    private readonly IMailcowSettingsRepository _repo;
    private readonly IEncryptionService _encryption;

    public UpdateMailcowSettingsCommandHandler(IMailcowSettingsRepository repo, IEncryptionService encryption)
    {
        _repo = repo;
        _encryption = encryption;
    }

    public async Task<MailcowSettingsDto> Handle(
        UpdateMailcowSettingsCommand request,
        CancellationToken cancellationToken)
    {
        var settings = await _repo.GetAsync(cancellationToken) ?? MailcowSettings.CreateEmpty();

        var apiKey = string.IsNullOrEmpty(request.ApiKey)
            ? settings.EncryptedApiKey
            : EncryptedSecret.FromCipherText(_encryption.Encrypt(request.ApiKey));

        settings.Replace(
            request.BaseUrl,
            apiKey,
            request.SkipTlsVerify,
            request.TimeoutSeconds,
            request.Enabled);

        var saved = await _repo.SaveAsync(settings, cancellationToken);
        return MailcowSettingsMapping.ToDto(saved);
    }
}
