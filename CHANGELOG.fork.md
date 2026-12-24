# Fork changelog

Changes that belong to this fork, newest first. Upstream releases stay in
[`CHANGELOG.md`](CHANGELOG.md). The format follows Keep a Changelog.

## [Unreleased]

### Added

- Product name and logo: the console, README and browser title say **AxiaCow**. Assembly names
  stay `Nelsar.Axia.*`.
- Create user can ask Mailcow to sync with LDAP immediately (`syncMailcow`). The console
  checkbox is on by default when the connection is ready. Axia queues Mailcow's identity sync
  (`mode: run`) and waits until the mailbox exists. `GET /api/v1/users/mailcow-sync` reports
  whether that is possible. Permission: `users.create`.
- Fork documentation: [`docs/fork/mailcow-ldap-sync.md`](docs/fork/mailcow-ldap-sync.md),
  [`docs/ru/fork-mailcow-ldap-sync.md`](docs/ru/fork-mailcow-ldap-sync.md).
- Mailcow aliases on the user edit form: list, add, and remove. The console reads
  `GET /api/v1/users/{id}/mailcow-aliases` and saves the desired list with `PUT /api/v1/users/{id}`
  (`aliases`). Permission: `users.update`. Only aliases whose sole destination is this mailbox
  are managed. Create user has no alias block.
- Fork documentation: [`docs/fork/mailcow-aliases.md`](docs/fork/mailcow-aliases.md),
  [`docs/ru/fork-mailcow-aliases.md`](docs/ru/fork-mailcow-aliases.md).
- Admin-only Mailcow connection settings: address, encrypted API key, skip TLS checks, timeout
  and enabled flag. Console: **Management → Mailcow**. API: `GET`/`PUT /api/v1/mailcow/settings`
  and `POST /api/v1/mailcow/settings/test`. Permission: `mailcow.manage`. GET never returns the key.
- Fork documentation: [`docs/fork/mailcow-settings.md`](docs/fork/mailcow-settings.md),
  [`docs/ru/fork-mailcow-settings.md`](docs/ru/fork-mailcow-settings.md).
- `GET /api/v1/auth/options`, anonymous, so the console can hide Register before anyone signs in.
  The login rate limit is not applied to this read.
- Fork documentation: [`docs/fork/self-registration.md`](docs/fork/self-registration.md),
  [`docs/ru/fork-self-registration.md`](docs/ru/fork-self-registration.md).
- User account lock and unlock from the console and from `PUT /api/v1/users/{id}`
  (`locked`: true/false). The users list, search rows, the user card, and `UserDto` now report `locked`.
  Permission: `users.update`. A caller cannot lock their own account.
- User "password never expires" from the same form and endpoint (`passwordNeverExpires`).
  `UserDto` reports `passwordNeverExpires`.
- Active Directory mapping:
  - lock → `userAccountControl` bit `ACCOUNTDISABLE` (`0x2`)
  - password never expires → bit `DONT_EXPIRE_PASSWD` (`0x10000`)
  - other bits of `userAccountControl` are preserved
- OpenLDAP mapping on the quick-start stand: auxiliary class `axiaAccountFlags` and
  `userAccountControl`, loaded from `deploy/quickstart/account-flags.schema.ldif`. Demo accounts
  are created with `userAccountControl: 512`.
- Fallback lock on a directory without `userAccountControl`: OpenLDAP password-policy
  `pwdAccountLockedTime=000001010000Z` when that overlay accepts the write, otherwise eDirectory
  `loginDisabled`. Unlock clears those as well as `ACCOUNTDISABLE`.
- Unlock is refused with a validation error when the account stays unavailable for another
  reason, for example an expired `accountExpires`.
- Fork documentation: [`FORK.md`](FORK.md), [`docs/fork/account-flags.md`](docs/fork/account-flags.md),
  [`docs/ru/fork-account-flags.md`](docs/ru/fork-account-flags.md).

### Changed

- The login page no longer offers self-registration by default. The Register tab is shown only
  when `GET /api/v1/auth/options` reports `allowSelfRegistration: true`.
- The quick-start API sets `Auth__AllowSelfRegistration=false` explicitly.
- Editing a user still writes `displayName`, `mail`, and optionally the password. The same
  request may now also send `locked`, `passwordNeverExpires`, and `aliases`. Omitting a field
  leaves that part unchanged, so older API clients keep working.
- Creating a user on OpenLDAP tries to attach `userAccountControl: 512` when the fork schema is
  present. A directory that rejects the attribute still creates the account.
- Production delegation notes now include write access to `userAccountControl` on user objects.
- Audit description of an update names a lock, unlock, or password-never-expires change.

### Compatibility

- `GET` user payloads gain two booleans. Clients that ignore unknown fields are unaffected.
- `PUT` remains valid with only `name`, `email`, and `password`. Omitting `aliases` leaves
  Mailcow aliases unchanged.
- `POST /users` remains valid with only `email`, `name`, and `password`. Omitting `syncMailcow`
  leaves Mailcow to its periodic sync.
- Mailcow LDAP IdP: mailbox Full name stays `displayName`. A locked AD-style account is the
  disabled `userAccountControl` Mailcow already understands.

### Upgrade notes for this stand

Restart the API so the `AddMailcowSettings` migration runs and Admin receives `mailcow.manage`
if this database was seeded earlier. On this stand the API container must be on the Mailcow
Docker network; `docker-compose.override.yml` attaches it.

An OpenLDAP volume created before this change does not have the new schema. Load
`deploy/quickstart/account-flags.schema.ldif` into `cn=schema,cn=config`, then add
`objectClass: axiaAccountFlags` and `userAccountControl: 512` to existing people. Recreating the
`ldap-data` and `ldap-config` volumes also works; that wipes the demo directory and lets the
quick start bootstrap it again.
