using MediatR;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;

namespace Nelsar.Axia.Application.Features.Users.Queries;

internal sealed record GetMailcowSyncAvailabilityQuery : IRequest<MailcowSyncAvailabilityDto>, IRequirePermission
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.UsersCreate;
}

internal sealed class GetMailcowSyncAvailabilityQueryHandler
    : IRequestHandler<GetMailcowSyncAvailabilityQuery, MailcowSyncAvailabilityDto>
{
    private readonly MailcowLdapSync _sync;

    public GetMailcowSyncAvailabilityQueryHandler(MailcowLdapSync sync)
    {
        _sync = sync;
    }

    public Task<MailcowSyncAvailabilityDto> Handle(
        GetMailcowSyncAvailabilityQuery request,
        CancellationToken cancellationToken) =>
        _sync.AvailabilityAsync(cancellationToken);
}
