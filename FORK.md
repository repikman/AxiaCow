# Fork notes

This repository is **AxiaCow**, a fork of [Nelsar/Axia](https://github.com/Nelsar/Axia). Remotes:

- `origin` — the fork (`repikman/AxiaCow`)
- `upstream` — Nelsar/Axia

The product name, console title and logo are AxiaCow. Assembly and namespace names stay
`Nelsar.Axia.*`, so a later merge from upstream remains possible.

## Can these changes be extensions?

Axia 0.3 has no plugin, module, or hook API. Providers, DTOs, the users module, and the console
are compiled into the product. Account lock and "password never expires" therefore have to live
in the same codebase.

What this fork does instead, so a later merge from `upstream/main` stays possible:

1. New behaviour is concentrated in new files (`AccountControlFlags.cs`, schema, fork docs).
2. Existing files receive the smallest patch that wires those files in.
3. Fork-only history is kept in [`CHANGELOG.fork.md`](CHANGELOG.fork.md), not in the upstream
   `CHANGELOG.md`.
4. Every upstream file this fork touches is listed below. On merge, start with that list.

Self-registration stays off by default: the login page hides Register unless
`Auth:AllowSelfRegistration` is turned on. See
[`docs/fork/self-registration.md`](docs/fork/self-registration.md).

Mailcow API connection settings are admin-only (`mailcow.manage`). See
[`docs/fork/mailcow-settings.md`](docs/fork/mailcow-settings.md).

Mailcow aliases are edited on the user form by anyone with `users.update`. See
[`docs/fork/mailcow-aliases.md`](docs/fork/mailcow-aliases.md).

Create user can ask Mailcow to sync with LDAP immediately. See
[`docs/fork/mailcow-ldap-sync.md`](docs/fork/mailcow-ldap-sync.md).

A true drop-in extension would require Axia itself to grow a plugin surface. Until then, merging
`upstream/main` and resolving the listed files is the update path.

## Updating from upstream

```bash
git fetch upstream
git merge upstream/main
```

Expect conflicts, if any, in the files listed under "Touched upstream files". After the merge:

```bash
dotnet build Nelsar.Axia.sln -warnaserror && dotnet test
cd frontend && npm ci && npm run build
```

If the quick-start OpenLDAP volume already exists, load the fork schema once (see
[`docs/fork/account-flags.md`](docs/fork/account-flags.md)). A fresh volume loads it from
`deploy/quickstart/account-flags.schema.ldif`.

## Touched upstream files

Backend:

- `Nelsar.Axia.Contracts/Common/UserDto.cs`
- `Nelsar.Axia.Contracts/Requests/UserUpdateRequest.cs`
- `Nelsar.Axia.Contracts/Requests/UserCreateRequest.cs`
- `Nelsar.Axia.Application/Features/Users/Commands/CreateUser.cs`
- `frontend/nginx.conf`
- `Nelsar.Axia.Domain/Entities/LdapUserInfo.cs`
- `Nelsar.Axia.Application/Interfaces/ILdapService.cs`
- `Nelsar.Axia.Contracts/Modules/IUsersModule.cs`
- `Nelsar.Axia.Application/Modules/UsersModule.cs`
- `Nelsar.Axia.Api/Controllers/UsersController.cs`
- `Nelsar.Axia.Application/Features/Users/UserDirectory.cs`
- `Nelsar.Axia.Application/Features/Users/Commands/UpdateUser.cs`
- `Nelsar.Axia.Application/Features/Users/Commands/Authenticate.cs`
- `Nelsar.Axia.Api/Controllers/AuthController.cs`
- `Nelsar.Axia.Domain/Authorization/Permissions.cs`
- `Nelsar.Axia.Domain/Resources/DomainMessages*.cs` and `*.resx`
- `Nelsar.Axia.Application/DependencyInjection.cs`
- `Nelsar.Axia.Infrastructure/Persistence/AppDbContext.cs`
- `Nelsar.Axia.Infrastructure/Persistence/IAppDbContext.cs`
- `Nelsar.Axia.Infrastructure/DependencyInjection.cs`
- `Nelsar.Axia.Infrastructure/Persistence/DbInitializer.cs`
- `Nelsar.Axia.Tests/DefaultGrantsTests.cs`
- `Nelsar.Axia.Tests/DatabaseContent.cs`
- `Nelsar.Axia.Application/Features/Users/Queries/GetUserById.cs`
- `Nelsar.Axia.Application/Features/Users/Queries/SearchUsers.cs`
- `Nelsar.Axia.Application/Resources/ApplicationMessages*.cs` and `*.resx`
- `Nelsar.Axia.Infrastructure/Identity/Abstractions/ILdapProvider.cs`
- `Nelsar.Axia.Infrastructure/Identity/LdapService.cs`
- `Nelsar.Axia.Infrastructure/Identity/Providers/StandardLdapProvider.cs`
- `Nelsar.Axia.Infrastructure/Identity/Providers/ActiveDirectoryProvider.cs`
- `Nelsar.Axia.Tests/UserServiceTests.cs`
- `Nelsar.Axia.Tests/UsersControllerIntegrationTests.cs`
- `Nelsar.Axia.Tests/AuthorizedPipeline.cs`
- `Nelsar.Axia.Tests/PrivilegeGuardTests.cs`

Console:

- `frontend/src/api/dto.ts`
- `frontend/src/api/index.ts`
- `frontend/src/containers/LoginPage.tsx`
- `frontend/src/components/login/LoginView.tsx`
- `frontend/src/main.tsx`
- `frontend/src/lib/navigation.ts`
- `frontend/src/hooks/useUserForm.ts`
- `frontend/src/components/users/UserFormDialog.tsx`
- `frontend/src/containers/UserFormDialogContainer.tsx`
- `frontend/css/styles.css`
- `frontend/src/components/users/UserDetailDialog.tsx`
- `frontend/src/components/users/UserTable.tsx`
- `frontend/src/lib/i18n/messages.*.ts`

Stand and docs:

- `docker-compose.yml`
- `deploy/quickstart/bootstrap.ldif`
- `docs/features.md`, `docs/directories.md`, `docs/api.md`, `docs/production.md`,
  `docs/access-control.md` and the same pages under `docs/<lang>/`
- `docs/README.md`, `docs/ru/README.md`
- `docker-compose.override.yml`

## New files in this fork

- `Nelsar.Axia.Infrastructure/Identity/AccountControlFlags.cs`
- `Nelsar.Axia.Tests/AccountControlFlagsTests.cs`
- `deploy/quickstart/account-flags.schema.ldif`
- `CHANGELOG.fork.md`
- `FORK.md`
- `docs/fork/account-flags.md`
- `docs/ru/fork-account-flags.md`
- `Nelsar.Axia.Contracts/Responses/AuthOptionsResponse.cs`
- `frontend/src/hooks/useAuthOptions.ts`
- `docs/fork/self-registration.md`
- `docs/ru/fork-self-registration.md`
- `Nelsar.Axia.Domain/Entities/MailcowSettings.cs`
- `Nelsar.Axia.Domain/Repositories/IMailcowSettingsRepository.cs`
- `Nelsar.Axia.Contracts/Common/MailcowSettingsDto.cs`
- `Nelsar.Axia.Contracts/Common/MailcowConnectionTestDto.cs`
- `Nelsar.Axia.Contracts/Requests/MailcowSettingsUpdateRequest.cs`
- `Nelsar.Axia.Contracts/Requests/MailcowConnectionTestRequest.cs`
- `Nelsar.Axia.Contracts/Modules/IMailcowSettingsModule.cs`
- `Nelsar.Axia.Application/Interfaces/IMailcowClient.cs`
- `Nelsar.Axia.Application/Modules/MailcowSettingsModule.cs`
- `Nelsar.Axia.Application/Features/MailcowSettings/`
- `Nelsar.Axia.Infrastructure/Persistence/Configurations/MailcowSettingsConfiguration.cs`
- `Nelsar.Axia.Infrastructure/Persistence/Repositories/MailcowSettingsRepository.cs`
- `Nelsar.Axia.Infrastructure/Mailcow/MailcowApiClient.cs`
- `Nelsar.Axia.Api/Controllers/MailcowSettingsController.cs`
- `Nelsar.Axia.Migrations.Sqlite/Migrations/*AddMailcowSettings*`
- `Nelsar.Axia.Migrations.PostgreSql/Migrations/*AddMailcowSettings*`
- `Nelsar.Axia.Tests/MailcowSettingsTests.cs`
- `frontend/src/containers/MailcowSettingsPage.tsx`
- `frontend/src/components/mailcow/MailcowSettingsView.tsx`
- `docs/fork/mailcow-settings.md`
- `docs/ru/fork-mailcow-settings.md`
- `Nelsar.Axia.Contracts/Common/UserMailcowAliasesDto.cs`
- `Nelsar.Axia.Application/Features/Users/MailcowAliases.cs`
- `Nelsar.Axia.Application/Features/Users/Queries/GetUserMailcowAliases.cs`
- `Nelsar.Axia.Tests/MailcowAliasesTests.cs`
- `docs/fork/mailcow-aliases.md`
- `docs/ru/fork-mailcow-aliases.md`
- `Nelsar.Axia.Contracts/Common/MailcowSyncAvailabilityDto.cs`
- `Nelsar.Axia.Application/Features/Users/MailcowLdapSync.cs`
- `Nelsar.Axia.Application/Features/Users/Queries/GetMailcowSyncAvailability.cs`
- `Nelsar.Axia.Tests/MailcowLdapSyncTests.cs`
- `docs/fork/mailcow-ldap-sync.md`
- `docs/ru/fork-mailcow-ldap-sync.md`
