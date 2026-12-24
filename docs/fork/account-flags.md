# Account lock and password never expires

This page documents the fork changes that let the console manage whether a mailbox account can
sign in, and whether its password expires. Upstream Axia already used the same directory flags
to decide that a session is no longer valid; it did not expose them on the user form.

Mailcow reads `displayName` as the mailbox Full name. That mapping is unchanged: the Name field
still writes `displayName`. What is new is availability of the account.

## What the operator can do

On **Users → Edit**:

| Control | Meaning |
| --- | --- |
| Account locked | The account cannot sign in. Unlocking reverses that, unless the directory still considers the account unavailable for another reason. |
| Password never expires | Active Directory `DONT_EXPIRE_PASSWD`. |

The users table shows **Locked** or **Active**. The user card shows both flags.

A signed-in administrator cannot lock their own account.

## API

`GET /api/v1/users`, `GET /api/v1/users/{id}` and search rows include:

```json
{ "locked": false, "passwordNeverExpires": false }
```

`PUT /api/v1/users/{id}` accepts the same two fields. Omit a field to leave it unchanged:

```json
{
  "name": "Ivan Petrov",
  "locked": true,
  "passwordNeverExpires": true
}
```

Permission: `users.update`. The same protected-account rules as any other user edit apply.

## Directory writes

| Directory | Lock | Password never expires |
| --- | --- | --- |
| Active Directory, Samba AD | set/clear `ACCOUNTDISABLE` (`0x2`) in `userAccountControl` | set/clear `DONT_EXPIRE_PASSWD` (`0x10000`) |
| OpenLDAP with this fork's schema | same `userAccountControl` bits, on auxiliary class `axiaAccountFlags` | same |
| OpenLDAP with the password-policy overlay, no `userAccountControl` | `pwdAccountLockedTime=000001010000Z` | not supported |
| eDirectory | `loginDisabled` | not supported |

The provider reads `userAccountControl` before writing it, so computer-trust bits and other
unrelated flags stay as they were.

Mailcow's AD disabled check looks at `userAccountControl`. Locking an account in this console
is therefore visible to Mailcow when the directory is AD-shaped.

## Quick-start OpenLDAP

The official Axia demo directory is plain `inetOrgPerson`. It has no `userAccountControl`. This
fork adds:

- `deploy/quickstart/account-flags.schema.ldif` — attribute `userAccountControl` and auxiliary
  class `axiaAccountFlags`
- demo accounts in `bootstrap.ldif` with `userAccountControl: 512` (enabled, password expires
  according to policy)

A volume created before this change needs the schema loaded once:

```bash
docker exec -i nelsar-axia-openldap-1 ldapadd -Y EXTERNAL -H ldapi:/// \
  < deploy/quickstart/account-flags.schema.ldif
```

Then add `objectClass: axiaAccountFlags` and `userAccountControl: 512` to each person, or
recreate the LDAP volumes and start the stack again.

## Delegation

On managed user OUs, the bind account needs write access to `userAccountControl` in addition to
`displayName` and `mail`. Password reset remains a separate right.

## Keeping the fork updateable

See [`FORK.md`](../../FORK.md). Axia has no plugin API; these changes are isolated files plus
small patches, with a list of upstream files to watch when merging `upstream/main`.
