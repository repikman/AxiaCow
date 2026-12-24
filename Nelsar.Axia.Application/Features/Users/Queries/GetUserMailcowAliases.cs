using MediatR;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;

namespace Nelsar.Axia.Application.Features.Users.Queries;

internal sealed record GetUserMailcowAliasesQuery(Guid Id) : IRequest<UserMailcowAliasesDto?>, IRequirePermission
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.UsersUpdate;
}

internal sealed class GetUserMailcowAliasesQueryHandler
    : IRequestHandler<GetUserMailcowAliasesQuery, UserMailcowAliasesDto?>
{
    private readonly UserDirectory _directory;
    private readonly MailcowAliases _aliases;

    public GetUserMailcowAliasesQueryHandler(UserDirectory directory, MailcowAliases aliases)
    {
        _directory = directory;
        _aliases = aliases;
    }

    public async Task<UserMailcowAliasesDto?> Handle(
        GetUserMailcowAliasesQuery request,
        CancellationToken cancellationToken)
    {
        var user = await _directory.ResolveAsync(request.Id);
        if (user is null)
            return null;

        return await _aliases.ReadAsync(user.Email, cancellationToken);
    }
}
