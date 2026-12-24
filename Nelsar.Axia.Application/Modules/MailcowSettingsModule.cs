using MediatR;
using Nelsar.Axia.Application.Features.Mailcow.Commands;
using Nelsar.Axia.Application.Features.Mailcow.Queries;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Contracts.Modules;
using Nelsar.Axia.Contracts.Requests;

namespace Nelsar.Axia.Application.Modules;

/// <summary>The Mailcow connection settings module.</summary>
internal sealed class MailcowSettingsModule : IMailcowSettingsModule
{
    private readonly ISender _sender;

    public MailcowSettingsModule(ISender sender)
    {
        _sender = sender;
    }

    public Task<MailcowSettingsDto> GetAsync(CancellationToken cancellationToken = default) =>
        _sender.Send(new GetMailcowSettingsQuery(), cancellationToken);

    public Task<MailcowSettingsDto> UpdateAsync(
        MailcowSettingsUpdateRequest request,
        CancellationToken cancellationToken = default) =>
        _sender.Send(
            new UpdateMailcowSettingsCommand(
                request.BaseUrl,
                request.ApiKey,
                request.SkipTlsVerify,
                request.TimeoutSeconds,
                request.Enabled),
            cancellationToken);

    public Task<MailcowConnectionTestDto> TestAsync(
        MailcowConnectionTestRequest request,
        CancellationToken cancellationToken = default) =>
        _sender.Send(
            new TestMailcowConnectionQuery(
                request.BaseUrl,
                request.ApiKey,
                request.SkipTlsVerify,
                request.TimeoutSeconds),
            cancellationToken);
}
