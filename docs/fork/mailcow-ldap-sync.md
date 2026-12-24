# Mailcow LDAP sync on create

When a user is created, the console can ask Mailcow to sync with LDAP immediately, instead of
waiting for Mailcow's periodic import. The option is a checkbox on **Create user**, on by
default when the Mailcow connection is enabled.

## Who may do it

Anyone who can create a user (`users.create`): UserCreator and Admin. The call uses the stored
Mailcow address and key. The console never sees the key.

If the connection is off or incomplete, the checkbox is disabled and create does not call
Mailcow. Periodic Mailcow sync, if configured there, still imports the account later.

## What happens

1. Axia refuses the create if the box is checked and Mailcow is not ready. The directory is
   not written.
2. The account is created in LDAP.
3. Axia calls `POST /api/v1/edit/identity-provider-sync` with `mode: run`. Mailcow queues the
   run; its cron starts it within a minute.
4. Axia polls `GET /api/v1/get/mailbox/{address}` until the mailbox exists, or 90 seconds pass.

`mode: force` is not used. That mode skips Mailcow's change limit and can disable mailboxes.

If the mailbox does not appear, the API returns 400. The LDAP account already exists; Mailcow's
periodic sync may still import it.

Self-registration and bulk create do not use this option.

## API

| Method | Path | Permission |
| --- | --- | --- |
| GET | `/api/v1/users/mailcow-sync` | `users.create` |
| POST | `/api/v1/users` | `users.create` |

GET returns `{ available, message }`.

POST accepts optional `syncMailcow`. Omitted or false keeps the previous behaviour.
