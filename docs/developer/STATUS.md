# APAZONE implementation status

Date: 2026-12-13 (Asia/Tehran). Work in progress. This file records implementation evidence rather than treating the master backlog as completed work.

## Inventory

- Root contains API/, apazone/, Android/, IOS/ and Documentation/. No Git repository, root AGENTS.md or original V2 source document was found.
- Existing backend consists of four net8.0 template projects. The previous weather sample source is preserved but excluded from the API compilation.
- Website, Android and iOS folders were initially empty.
- SQL Server 16.0.1000.6 is running locally. Initial restricted-shell connection failed; Windows integrated connection succeeded with the required local access.
- Node 22.13.0 and .NET SDK 9.0.100 with .NET 8 runtime are present. No macOS/Xcode environment is available here.

## Ordered modules

| Priority | Module | Actual status |
| --- | --- | --- |
| 1 | Foundation | Layers wired, CQRS/MediatR, SQL model/migration, errors, migration-aware readiness, atomic app/audit/outbox writes implemented and checked; outbox dispatcher/worker and broader infrastructure remain pending |
| 2 | Authentication and authorization | Development email/password cookie sessions, CSRF, lockout, rate limiting, publisher authorization implemented; OTP/MFA and production verification incomplete; public production registration disabled |
| 3 | Publisher and team | Workspace creation and membership isolation implemented; KYC/contracts/team invitation and ownership flows pending |
| 4 | Apps | Create/list/search/edit drafts and SQL concurrency implemented; media/localization/wizard autosave pending |
| 5 | Releases and files | Admin-curated local/external releases, private uploads, scanner gate, immutable artifacts and replacement history implemented; full package-signature/review pipeline remains pending |
| 6 | Admin and moderation | Independent admin for users/roles/sessions, metadata and audit implemented; release moderation depends on unimplemented release pipeline |
| 7 | Catalog/storefront | Public read API and initial reference-based web shell implemented; published-only query; categories/details/search indexing pending |
| 8 | Download/update | Anonymous app/detail/download pages and local range/ETag delivery implemented; update protocols and iOS distribution remain pending |
| 9 | User reviews | Not implemented |
| 10 | Billing and ledger | Not implemented |
| 11 | Payouts | Not implemented |
| 12 | Analytics | Actual app-state counts only; event ingestion and sales/quality reports not implemented |
| 13 | Notifications/support | Not implemented |
| 14 | Publisher API/SDK/webhooks | Not implemented |
| 15 | Ads | Not implemented |
| 16 | AI | Not implemented |
| After web/backend | Android and iOS | Not started, preserving requested order |

## Changed files

- API/Directory.Build.props and existing csproj/solution files: dependencies, layer references, build and restore settings.
- API/Domain/{Publishers,Apps,Operations}: models and invariants.
- API/Application/{Abstractions,Features}: ports, DTOs, commands, queries, handlers and authorization pipeline.
- API/Infrastructure/Persistence: Identity SQL context, mappings and repositories.
- API/Apazone/{Program.cs,Services,Controllers,appsettings.Development.json}: host, errors, authentication and routes.
- API/Tests: domain and real-SQL integration checks.
- apazone/: strict TypeScript Next.js app, API client, query cache, RTL CSS, public catalog, account flow, publisher workspace, dashboard and app drafts.
- design/: reference mapping and gaps. Documentation/ADR/: recorded owner architecture decision. README.md: developer commands and limitations.

## Verification evidence

| Command/action | Observed result |
| --- | --- |
| `dotnet build API/Apazone/Apazone.sln --no-restore` | Exit 0; zero warnings and zero errors, including test project |
| `dotnet ef migrations add InitialFoundation --project API/Infrastructure --startup-project API/Apazone --output-dir Persistence/Migrations` | Exit 0; migration and model snapshot generated |
| `dotnet ef database update --project API/Infrastructure --startup-project API/Apazone -- --environment Development` | Exit 0; InitialFoundation applied to Apazone_Development |
| `dotnet run --project API/Tests --no-build --no-restore` | Exit 0; 22 checks passed against a new isolated SQL database, then database cleanup completed |
| `APAZONE_HTTP_ORIGIN=http://127.0.0.1:3100 node API/Tests/http-smoke.mjs` | Exit 0; 25 HTTP checks passed through Next.js proxy, cookies and real SQL |
| `pnpm typecheck` | Exit 0 after importing generated OpenAPI response types |
| `pnpm format:check` | Exit 0; all matched source files passed Prettier |
| `pnpm build` | Final build exit 0 after generated contract integration; all seven routes generated successfully |
| OpenAPI export and TypeScript generation | Exit 0; API/contracts/openapi.json and apazone/src/lib/generated/api.d.ts; web client imports generated DTO types |
| Browser and desktop inventory | Unavailable: browser access host and native computer-use pipe both unavailable; no visual acceptance or screenshots claimed |

Raw test evidence: [HTTP checks](../../Documentation/Reports/http-smoke.txt), [SQL checks](../../Documentation/Reports/sql-checks.txt).

The HTTP checks create uniquely named DEMO users and a DEMO app draft in the development database. They do not contact providers or populate the public catalog. Their random test credentials are not printed or committed. Run once per auth rate-limit window; immediate repeated smoke runs can correctly encounter HTTP 429.

## Findings corrected during verification

- Restricted-shell SQL authentication and npm registry access failed; necessary local access resolved both.
- The first no-build migration invocation used a pre-migration binary and created an empty development database. A subsequent build/update applied the generated migration; real SQL tests verify the schema.
- Port 3000 was already used by another process; test web used port 3100 without stopping the other application.
- The original MVC antiforgery attribute required view-specific registration; replaced with a dedicated API CSRF filter and verified valid/invalid tokens through HTTP.
- OpenAPI schema ID collisions and missing C# nullability metadata were corrected before client generation.
- Session cache is cleared at login/logout so a new account cannot briefly reuse a previous account's client cache.

## Blocking acceptance gaps / next slice

The overall request is **not complete**. The first web slice is functionally checked but has not passed mandatory browser/visual acceptance because the browser/desktop access host is unavailable. Restoring that tool is needed for screenshot, viewport, keyboard and screen-reader inspection; no visual success is claimed.

Other work remains implementation work, not completed functionality: OTP/MFA, provider-backed publisher verification, contracts and team management; media/localization and full app wizard; all release/moderation/download/finance/analytics/support/API/ads/AI modules. Real SMS/KYC/payment/storage/scanner integrations also require provider and policy configuration. Outbox messages are stored atomically but not dispatched.

Next in the requested order: finish authentication/verification and publisher/team acceptance, then complete app media/wizard and release upload/scan/review flow. Android and IOS source implementation remains unstarted, preserving the explicit instruction to begin native apps after web/backend modules.

The development API/web processes used for tests are stopped after checks. No IIS deployment, public publishing, paid provider provisioning or Git commit was performed. This directory was not a Git repository.
## 2026-12-14 — Requested development administrator

- Provisioned the requested username-only account in Apazone_Development with the separate ASP.NET Identity Admin role. The password was supplied through process environment variables, hashed through Identity and not printed or committed. No production database or server role was changed.
- Login now accepts username or email; public registration retains email validation and its existing password policy. The one-time provisioning utility alone accepted the exact requested password format; global registration policy was not relaxed.
- Session response exposes the current username and Admin flag. Studio account display uses the username when no email is attached. No publisher-membership bypass or completed admin panel is implied.
- Verification: backend build exit 0 with zero warnings/errors; requested username/password authenticated through the frontend proxy and the resulting cookie contained the Admin role; verification session signed out.
- HTTP regression: 26 checks passed, including a public registration request that attempted to grant itself Admin and remained non-admin. Evidence: Documentation/Reports/auth-regression.txt.
- API was restarted on 127.0.0.1:5205; development web remains on 127.0.0.1:3100.
## 2026-12-14 — Independent administration

Backend upgraded to net10.0 with EF/Identity 10.0.16; verified local SDK 10.0.405. Separate admin MFA/enrollment cookies and CQRS authorization, SQL-backed role policies, atomic audited/idempotent mutations, MFA replay protection, encrypted authenticator storage, hashed one-use recovery codes and immediate stamp revocation are implemented. The AdminControl additive migration has been applied to the development database. The requested administrator's credentials/MFA have not been changed.

Frontend has a separate RTL admin layout and login, dashboard, user list/details/actions, publishers/apps metadata lists, audit and account security. APAZONE_ADMIN_ONLY enables a separately hosted admin process with public/Studio routes unavailable. Production CSP uses a per-request nonce; admin pages render dynamically and are no-store/noindex. API contracts are regenerated from OpenAPI. Offline create/reset-mfa utility and IIS/SQL templates are provided.

See Documentation/Reports/admin-readiness.md for final checks and Documentation/Deployment/IIS.md for deployment/recovery. Earlier dated net8/no-admin inventory above describes the starting point. General-user verification, release processing and finance/native modules remain unimplemented; administrator MFA does not imply those are complete. No IIS or public deployment has been performed.
## 2026-12-14 — Administrator curation and anonymous download slice

Added StoreDistribution migration, distribution CQRS ports/handlers, private staged artifacts, ClamAV-gated installer upload, Development-only PNG demos, approved external source publication, audited/idempotent release replacement and revocation. Only Admin receives apps:write. The website has linked/paginated app cards, server-rendered /apps/{id} and /apps/{id}/download pages; no login is required to download published content. Dedicated admin host isolation is preserved. The admin editor is /admin/apps/new and /admin/apps/{id}.

The owner clarified that an image should stand in for software during tests. Thirty fictitious demo listings were seeded in Apazone_Development; all share one generated PNG and explicitly say they are not installers. No real third-party software was imported. Demo content is blocked/hidden in Production. Existing requested admin credentials and the temporary Development password-only setting are preserved.

See Documentation/Deployment/Distribution.md and Documentation/Reports/distribution-readiness.md for final evidence, file paths and release boundaries. Actual ClamAV service, package identity/signature validation and IIS deployment/browser acceptance are not implied by the demo tests.