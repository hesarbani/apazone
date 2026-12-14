# آپازون — Apazone

فارسی، RTL، بازار ایران. Backend: ASP.NET Core / Clean Architecture / CQRS / MediatR / SQL Server. Website, publisher Studio and independent administration: Next.js.

## Repository

| Path | Responsibility |
| --- | --- |
| API/Domain | Business entities and invariants |
| API/Application | Commands, queries, handlers, authorization pipeline and ports |
| API/Infrastructure | Identity, EF Core, SQL Server and repository implementations |
| API/Apazone | HTTP API, cookie authentication, CSRF, OpenAPI and composition root |
| API/Tests | Isolated real-SQL integration checks and domain checks |
| apazone | Website, developer Studio and independent admin portal |
| API/AdminTests | Isolated HTTP/MFA/security/permission checks |
| API/AdminProvisioning | Offline administrator bootstrap and MFA recovery |
| Android | Android implementation location (not implemented yet) |
| IOS | iOS implementation location (not implemented yet) |

See [implementation status](docs/developer/STATUS.md) for what actually works and what remains.

## Development

Use .NET 10 and SQL Server. The locally verified SDK is 10.0.405; scripts/dotnet.ps1 selects .local/dotnet when installed. Frontend production runtime is patched Node 24 LTS.

Development configuration uses Windows integrated authentication against a dedicated `Apazone_Development` database on localhost. No SQL passwords are committed. Set `ConnectionStrings__DefaultConnection` to override. Never point development migrations or integration tests at a production database.

```powershell
./scripts/dotnet.ps1 restore API/Apazone/Apazone.sln
./scripts/dotnet.ps1 tool restore
./scripts/dotnet.ps1 ef database update --project API/Infrastructure --startup-project API/Apazone -- --environment Development
./scripts/dotnet.ps1 run --project API/Apazone --launch-profile http
```

API: `http://localhost:5205/swagger`. Health: `/api/v1/health/live` and `/api/v1/health/ready`. Readiness returns 503 when SQL Server cannot be reached. Database migrations are an explicit operation, never an API startup side effect.

```powershell
cd apazone
npx --yes pnpm@10.26.2 install --frozen-lockfile
npx --yes pnpm@10.26.2 dev
```

Web defaults to `http://127.0.0.1:3000`; this workspace uses `http://127.0.0.1:3100` because port 3000 belongs to another app. Next.js proxies `/api/*` to `API_ORIGIN`, default `http://127.0.0.1:5205`. Use one browser origin for sessions and CSRF. API and web must both be started locally. The first development user registers through `/login`, signs in, creates a publisher workspace and saves an app draft.

## Checks

```powershell
./scripts/dotnet.ps1 build API/Apazone/Apazone.sln
./scripts/dotnet.ps1 run --project API/Tests
cd apazone
npx --yes pnpm@10.26.2 typecheck
npx --yes pnpm@10.26.2 build
```

The console integration checks create a uniquely named `Apazone_Test_<guid>` SQL database, apply migrations and delete only that database in cleanup. A principal with permission to create/delete test databases is required. `APAZONE_TEST_SQL` overrides the server/authentication options, while the test always replaces the database name. No skipped test counts as a pass.

## Current limitations

This is the initial foundation and draft-management slice, not the completed store. Production registration is disabled. General-user OTP, real verification providers, full package-signature/review automation, payments/ledger/payouts, notifications and mobile applications are pending. Admin-curated publication and anonymous downloads are implemented; real installer uploads require configured ClamAV. No scan is presented as a guarantee of harmlessness. Catalog displays only explicitly published current releases; developer Studio still creates drafts.
The checked-in OpenAPI contract is API/contracts/openapi.json. After exporting a changed development API contract, run `pnpm generate:api` inside apazone/; the web API wrapper imports the generated DTO types.
See Documentation/Reports/admin-readiness.md for current admin verification evidence. Browser/visual acceptance is blocked by unavailable computer/browser access; the remaining modules and both native apps are not complete.

## Independent administration

Local login: http://127.0.0.1:3100/admin/login. Dedicated admin-only process: http://127.0.0.1:3200/admin/login. Existing development admin credentials work, followed by mandatory authenticator enrollment performed by the account owner. The password is not stored in repository configuration.

Admin includes actual dashboard counts, searchable users and details, user creation, disable/reactivate, four platform roles, revoke sessions, unlock, publisher/app metadata, append-only audit and recovery-code management. It uses a separate twenty-minute cookie, mandatory MFA, recent-factor verification for writes, CSRF, concurrency and idempotency. For independent hosting, set APAZONE_ADMIN_ONLY=true and run the optimized Next build with scripts/Start-Admin.ps1. Runtime routing denies the public/Studio pages and APIs on that process.

Read [IIS deployment and recovery](Documentation/Deployment/IIS.md) before production use. Ordinary-user email activation, unimplemented platform modules, browser acceptance and actual IIS staging remain explicit limitations; a successful build alone is not release acceptance.
Temporary owner-requested development setting: AdminSecurity:DevelopmentPasswordOnly=true in API/Apazone/appsettings.Development.json allows admin password-only login. Production still requires MFA. Set false and restart the API to restore MFA in development without deleting authenticator setup.
## Store publication and anonymous downloads

Open http://127.0.0.1:3100 for the public catalog. App cards lead to /apps/{id} and /apps/{id}/download; published content is downloadable without an account. Administrators use http://127.0.0.1:3200/admin/apps to upload a file or register an approved external download source, publish a version, replace it or revoke it.

Thirty owner-requested fictitious entries are available for download testing. They share assets/demo/apazone-demo.png, generated with image_gen, and are clearly marked PNG demo files rather than installers. Demo records and uploads are excluded in Production. Real installer uploads require configured ClamAV; external HTTPS downloads use the configured exact-host allowlist and do not claim server-side scanning. See Documentation/Deployment/Distribution.md and Documentation/Reports/distribution-readiness.md.