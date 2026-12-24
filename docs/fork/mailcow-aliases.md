# Mailcow aliases

This fork can create and delete Mailcow aliases for a user from the same form that edits the
account. The mailbox is the user's `mail`. Saving the user writes the directory first, then
makes Mailcow match the alias list on the form.

## Who may do it

Anyone who can edit a user (`users.update`): UserEditor and Admin. The Mailcow settings page
stays admin-only (`mailcow.manage`). Alias calls use the stored address and key; the console
never sees the key.

The connection must be enabled. If it is off, incomplete, or Mailcow cannot be read, the form
says so and saving the user leaves aliases unchanged.

## The form

On **Edit user** the console loads `GET /api/v1/users/{id}/mailcow-aliases`. That read is
separate from the user list, so opening Users does not call Mailcow.

The form shows a list: each alias has **Remove**, and a field plus **Add alias** appends one.
Save sends the resulting list. Create user has no alias block: Mailcow may not have the mailbox
until LDAP sync has run.

A textarea with one alias per line was not used. Removing a line by accident is easy, and a
Mailcow error belongs to one address.

## What Axia manages

Axia lists and changes only aliases whose sole destination is this mailbox. An alias that also
delivers to someone else, and a domain catch-all (`@domain`), are left alone: deleting them
would take mail away from other recipients.

The alias cannot be the mailbox address itself. Mailcow still decides whether the alias domain
exists and whether the mailbox is present.

Changing the user's email does not move old aliases. After the save, the form manages aliases
of the new mailbox.

## API

| Method | Path | Permission |
| --- | --- | --- |
| GET | `/api/v1/users/{id}/mailcow-aliases` | `users.update` |
| PUT | `/api/v1/users/{id}` | `users.update` |

GET returns `{ available, mailbox, aliases, message }`. `available: false` means the form
should not send aliases.

PUT accepts optional `aliases`. Omitted or null leaves Mailcow unchanged. An empty array
removes every alias Axia manages for that mailbox.

Mailcow calls:

- `GET /api/v1/get/alias/all`
- `POST /api/v1/add/alias` with `{ active, address, goto, sogo_visible }`
- `POST /api/v1/delete/alias` with a JSON array of alias ids

An empty alias list from Mailcow may be `{}` rather than `[]`. A write can answer HTTP 200
with `type: danger`; that is treated as a failure. The console is told that Mailcow refused
the change; the Mailcow wording is not copied into the API error, because it can contain an
address.
