using FluentValidation;
using MediatR;
using Nelsar.Axia.Application.Common.Auditing;
using Nelsar.Axia.Application.Common.Authorization;
using Nelsar.Axia.Application.Common;
using Nelsar.Axia.Application.Interfaces;
using Nelsar.Axia.Application.Resources;
using Nelsar.Axia.Contracts.Abstractions;
using Nelsar.Axia.Contracts.Common;
using Nelsar.Axia.Domain.Authorization;
using Nelsar.Axia.Domain.Events;
using Nelsar.Axia.Domain.Exceptions;
using Nelsar.Axia.Domain.ValueObjects;

namespace Nelsar.Axia.Application.Features.Users.Commands;

/// <summary>Null when there is no such account.</summary>
internal sealed record UpdateUserCommand(
    Guid Id,
    string Name,
    string? Email,
    string? Password,
    bool? Locked = null,
    bool? PasswordNeverExpires = null,
    string[]? Aliases = null) : IRequest<UserDto?>, IRequirePermission, IAuditedCommand
{
    /// <inheritdoc />
    public string RequiredPermission => Permissions.UsersUpdate;

    /// <inheritdoc />
    public string AuditTarget => Id.ToString();

    /// <inheritdoc />
    public string? AuditDescription
    {
        get
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(Password))
                parts.Add("password reset");
            if (Locked == true)
                parts.Add("account locked");
            if (Locked == false)
                parts.Add("account unlocked");
            if (PasswordNeverExpires == true)
                parts.Add("password never expires set");
            if (PasswordNeverExpires == false)
                parts.Add("password never expires cleared");
            if (Aliases is not null)
                parts.Add("mailcow aliases updated");
            return parts.Count == 0 ? null : string.Join(", ", parts);
        }
    }
}

internal sealed class UpdateUserCommandValidator : AbstractValidator<UpdateUserCommand>
{
    public UpdateUserCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty();
    }
}

internal sealed class UpdateUserCommandHandler : IRequestHandler<UpdateUserCommand, UserDto?>
{
    private readonly ILdapService _ldapService;
    private readonly IDomainEventPublisher _events;
    private readonly UserDirectory _directory;
    private readonly PrivilegeGuard _privilegeGuard;
    private readonly ICurrentUser _currentUser;
    private readonly MailcowAliases _mailcowAliases;

    public UpdateUserCommandHandler(
        ILdapService ldapService,
        IDomainEventPublisher events,
        UserDirectory directory,
        PrivilegeGuard privilegeGuard,
        ICurrentUser currentUser,
        MailcowAliases mailcowAliases)
    {
        _ldapService = ldapService;
        _events = events;
        _directory = directory;
        _privilegeGuard = privilegeGuard;
        _currentUser = currentUser;
        _mailcowAliases = mailcowAliases;
    }

    public async Task<UserDto?> Handle(UpdateUserCommand request, CancellationToken cancellationToken)
    {
        var user = await _directory.ResolveAsync(request.Id);
        if (user == null)
            return null;

        // users.update is what lets a caller reset a password, and on its own it said nothing
        // about whose: an editor could reset an administrator's and sign in as them. Refused
        // when the account can do anything the caller cannot. See PrivilegeGuard.
        await _privilegeGuard.EnsureMayManageAccountAsync(user.Dn, cancellationToken);

        if (request.Locked == true
            && !string.IsNullOrWhiteSpace(_currentUser.DistinguishedName)
            && string.Equals(user.Dn, _currentUser.DistinguishedName, StringComparison.OrdinalIgnoreCase))
        {
            throw new DomainValidationException(ApplicationMessages.CannotLockOwnAccount());
        }

        // Validated and normalised here rather than inside the provider, so the address
        // actually written to the directory is byte-for-byte the one the new id derives from.
        var newEmail = string.IsNullOrWhiteSpace(request.Email) ? null : Email.Create(request.Email).Value;

        if (newEmail != null && !string.Equals(newEmail, user.Email, StringComparison.OrdinalIgnoreCase))
            await _directory.EnsureAddressIsFreeAsync(newEmail, user.Dn);

        // By DN: the entry just checked is the entry changed. The address would be searched for
        // again, and could find a different entry that shares it.
        await _ldapService.UpdateUserAsync(user.Dn, request.Name, newEmail, request.Password);

        if (request.Locked is not null || request.PasswordNeverExpires is not null)
            await _ldapService.SetUserAccountFlagsAsync(user.Dn, request.Locked, request.PasswordNeverExpires);

        var email = newEmail ?? user.Email;

        // After the directory write: aliases deliver to the address the account now has.
        // Omitting the field leaves Mailcow alone, so older clients keep working.
        if (request.Aliases is not null)
            await _mailcowAliases.SyncAsync(email, request.Aliases, cancellationToken);

        // Falls back to the login for the same reason the id derivation does: an account with no
        // mail is still addressed by something, and BuildUserId given an empty string invents a
        // random Guid rather than deriving one.
        var address = string.IsNullOrWhiteSpace(email) ? user.Username : email;

        var refreshed = await _ldapService.GetUserByDnAsync(user.Dn);

        // A new instance rather than a mutation: the object we just read is the very instance
        // handed to everyone else holding it from the cache, so mutating it would publish a
        // half-applied update to concurrent readers.
        var updated = new UserDto
        {
            // The id is derived from the address (see DeterministicIdFactory), so changing the
            // address changes the id. Returning the old one would hand back a handle that
            // resolves to nothing on the very next request.
            Id = DeterministicIdFactory.BuildUserId(address),
            Email = email,
            Username = user.Username,
            Name = request.Name,
            Role = user.Role,
            Dn = user.Dn,
            Groups = refreshed?.Groups ?? user.Groups,
            Locked = refreshed?.IsDisabled ?? request.Locked ?? user.Locked,
            PasswordNeverExpires = refreshed?.PasswordNeverExpires ?? request.PasswordNeverExpires ?? user.PasswordNeverExpires
        };

        if (updated.Id != request.Id)
            await _directory.ForgetAsync(request.Id);

        await _directory.RememberAsync(updated);
        await _events.PublishAsync(new UserUpdated(updated.Id, updated.Email));
        return updated;
    }
}
