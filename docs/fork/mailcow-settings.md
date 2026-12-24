# Mailcow connection settings

This fork will change some Mailcow parameters through the Mailcow API. The first piece is a
place to store how Axia reaches that API. Only an administrator can open the page or call the
endpoints.

## What is stored

| Field | Meaning |
| --- | --- |
| Address | Origin of Mailcow, for example `https://mail.example.com`. No path and no credentials in the URL. |
| API key | Read-write Mailcow key, sent as `X-API-Key`. Stored encrypted. GET never returns it; `apiKeySet` only says whether one is stored. An empty key on save keeps the stored one. |
| Skip TLS checks | Accept a self-signed certificate or a name that does not match. Needed on this stand. Leave off against a publicly trusted Mailcow. |
| Timeout | 5–120 seconds. Default 15. |
| Enabled | Later Mailcow operations will refuse to run while this is off. Settings can still be saved as a draft. |

The console page is **Management → Mailcow**. The same data is at:

| Method | Path | Permission |
| --- | --- | --- |
| GET | `/api/v1/mailcow/settings` | `mailcow.manage` |
| PUT | `/api/v1/mailcow/settings` | `mailcow.manage` |
| POST | `/api/v1/mailcow/settings/test` | `mailcow.manage` |

`mailcow.manage` is in the permission catalogue and is granted to Admin on a fresh database.
On an existing database the API start-up grants Admin any catalogue permission it does not yet
hold: Admin is not editable and must hold everything. The seed itself still writes only into an
empty table.

A caller without the permission gets `403`. The menu item and the route are hidden without it.

## Test connection

**Test connection** calls `GET {address}/api/v1/get/status/containers` with the key from the
form, or with the stored key if the field is empty. The probe does not save. A failed probe is
still HTTP 200 with `success: false` and a reason.

The address must be reachable from the **API container**, not from the browser. On this stand
Mailcow publishes HTTPS on the host as `127.0.0.1:443`; inside the API container that address
is the container itself. `docker-compose.override.yml` attaches the API to
`mailcowdockerized_mailcow-network`. Use `https://nginx-mailcow` and turn on skip TLS checks.

## What this step does not do

Saving the connection does not create mailboxes. Alias create and delete from the user edit
form use the stored address and key; see [`mailcow-aliases.md`](mailcow-aliases.md).
