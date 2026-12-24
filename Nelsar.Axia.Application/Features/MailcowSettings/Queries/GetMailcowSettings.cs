using MediatR;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Repositories;

using Nelsar.Axia.Application.Features.Mailcow;

namespace Nelsar.Axia.Application.Features.Mailcow.Queries;

internal sealed record GetMailcowSettingsQuery : IRequest<MailcowSettingsDto>, IRequirePermission
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.MailcowManage;
}

internal sealed class GetMailcowSettingsQueryHandler
    : IRequestHandler<GetMailcowSettingsQuery, MailcowSettingsDto>
{
    private readonly IMailcowSettingsRepository _repo;

    public GetMailcowSettingsQueryHandler(IMailcowSettingsRepository repo) => _repo = repo;

    public async Task<MailcowSettingsDto> Handle(
        GetMailcowSettingsQuery request,
        CancellationToken cancellationToken)
    {
        var settings = await _repo.GetAsync(cancellationToken);
        return settings is null ? MailcowSettingsMapping.Empty() : MailcowSettingsMapping.ToDto(settings);
    }
}
