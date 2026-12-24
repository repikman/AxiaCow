# Self-registration on the login page

This fork does not offer registration on the Axia login page. That is the default.

Upstream Axia already refuses `POST /api/v1/auth/register` unless a deployment sets
`Auth:AllowSelfRegistration=true`. The console still showed a Register tab, so a person could
open the form and only then learn that the API would not create the account.

## Default

| Surface | Default in this fork |
| --- | --- |
| Login page | Sign-in form only. No Register tab. |
| `POST /api/v1/auth/register` | `404`, same as upstream. |
| `GET /api/v1/auth/options` | `{ "allowSelfRegistration": false }` |
| Quick-start compose | `Auth__AllowSelfRegistration=false` |

Administrators create accounts with `POST /api/v1/users` or the Users screen, behind
`users.create`.

## If a deployment turns registration on

Set `Auth:AllowSelfRegistration=true`. The console reads `GET /api/v1/auth/options` and then
shows the Register tab. Leave the setting off unless the deployment really wants open
self-registration: the endpoint writes to the directory with only a rate limiter in front of it.

If the console cannot read `/auth/options`, it keeps Register hidden.
