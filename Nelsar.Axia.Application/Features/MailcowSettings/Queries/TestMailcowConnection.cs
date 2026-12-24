using FluentValidation;
using MediatR;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Application.Resources;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Entities;
using Nelsar.Axia.Domain.Repositories;

using Nelsar.Axia.Application.Features.Mailcow;

namespace Nelsar.Axia.Application.Features.Mailcow.Queries;

internal sealed record TestMailcowConnectionQuery(
    string? BaseUrl,
    string? ApiKey,
    bool? SkipTlsVerify,
    int? TimeoutSeconds) : IRequest<MailcowConnectionTestDto>, IRequirePermission
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.MailcowManage;
}

internal sealed class TestMailcowConnectionQueryValidator : AbstractValidator<TestMailcowConnectionQuery>
{
    public TestMailcowConnectionQueryValidator()
    {
        RuleFor(c => c.TimeoutSeconds)
            .InclusiveBetween(MailcowSettings.MinimumTimeoutSeconds, MailcowSettings.MaximumTimeoutSeconds)
            .When(c => c.TimeoutSeconds.HasValue);
        RuleFor(c => c.BaseUrl).MaximumLength(MailcowSettings.MaximumBaseUrlLength);
        RuleFor(c => c.ApiKey).MaximumLength(MailcowSettings.MaximumApiKeyLength);
    }
}

internal sealed class TestMailcowConnectionQueryHandler
    : IRequestHandler<TestMailcowConnectionQuery, MailcowConnectionTestDto>
{
    private readonly IMailcowSettingsRepository _repo;
    private readonly IEncryptionService _encryption;
    private readonly IMailcowClient _client;

    public TestMailcowConnectionQueryHandler(
        IMailcowSettingsRepository repo,
        IEncryptionService encryption,
        IMailcowClient client)
    {
        _repo = repo;
        _encryption = encryption;
        _client = client;
    }

    public async Task<MailcowConnectionTestDto> Handle(
        TestMailcowConnectionQuery request,
        CancellationToken cancellationToken)
    {
        var stored = await _repo.GetAsync(cancellationToken) ?? MailcowSettings.CreateEmpty();

        var baseUrl = MailcowSettings.NormalizeBaseUrl(
            string.IsNullOrWhiteSpace(request.BaseUrl) ? stored.BaseUrl : request.BaseUrl);

        if (baseUrl.Length == 0)
            return new MailcowConnectionTestDto(false, null, ApplicationMessages.MailcowProbeNotConfigured());

        var apiKey = request.ApiKey;
        if (string.IsNullOrEmpty(apiKey))
        {
            if (stored.EncryptedApiKey.IsEmpty)
                return new MailcowConnectionTestDto(false, null, ApplicationMessages.MailcowApiKeyMissing());

            apiKey = _encryption.Decrypt(stored.EncryptedApiKey.Reveal());
        }

        var skipTls = request.SkipTlsVerify ?? stored.SkipTlsVerify;
        var timeout = request.TimeoutSeconds ?? stored.TimeoutSeconds;

        var probe = await _client.ProbeAsync(baseUrl, apiKey, skipTls, timeout, cancellationToken);
        return new MailcowConnectionTestDto(probe.Success, probe.StatusCode, probe.Message);
    }
}
