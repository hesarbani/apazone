# Independent administration — readiness evidence

Date: 2026-12-14. Status: implemented and automatically verified for existing Apazone models; public production acceptance remains pending the environment gates below.

## Running local services

- Dedicated admin: http://127.0.0.1:3200/admin/login — optimized Next build, APAZONE_ADMIN_ONLY=true.
- Website/Studio: http://127.0.0.1:3100 — separate optimized Node process.
- API: http://127.0.0.1:5205 — final Release publish binary, Development environment and the existing development SQL database. Optimized frontend does not imply the backend is running with Production settings locally.
- Port 3000 belongs to another application and was not stopped.

The existing apazoneadmin account/password/role have not been replaced, and its authenticator has not been enrolled by the agent. On first login the account owner enters a valid unused email if missing, scans the locally generated authenticator QR, confirms a code and stores the ten recovery codes. Email attachment is audited and does not mark ownership verified.

## Implemented scope

Separate admin layout, cookie scheme and five-minute enrollment ticket; mandatory TOTP with replay prevention; twenty-minute absolute session; fresh MFA required for sensitive writes; one-use hashed recovery codes; authenticator key encryption; CSRF and Secure production cookies; SQL-backed least-privilege roles; searchable/paginated users, user details and publisher memberships; ordinary-user creation, disable/reactivate, root-controlled roles, session revocation and unlock; publisher/app metadata lists; actual dashboard counts; append-only administrator audit; native confirmation dialogs with reason; optimistic concurrency and idempotent audited mutations; CSP nonce/no-store/noindex; optional independent admin-only host; offline provisioning/recovery utility; IIS/SQL templates and CI workflow.

## Verification

| Check | Result | Evidence |
| --- | --- | --- |
| Administrator HTTP, MFA/recovery, CSRF, permission, transaction/concurrency and Production-cookie checks | 59 passed on a new isolated SQL database, then database deleted | [admin-security.txt](admin-security.txt) |
| Optimized dedicated-admin HTTP/CSP/routing checks | 18 passed | [admin-web.txt](admin-web.txt) |
| Existing SQL/domain/tenant checks on .NET 10 | 22 passed | [foundation-net10.txt](foundation-net10.txt) |
| Existing website/Studio HTTP regression through Next proxy | 26 passed | [http-net10.txt](http-net10.txt) |
| Total functional/security assertions | 125 passed | Four reports above |
| Release API publish / offline provisioning compile | Exit 0, utility zero warnings/errors | Local .local/api-publish.log and .local/admin-provisioning-build.log |
| Final frontend typecheck, Prettier, optimized build on Node 24 | Exit 0; all admin routes dynamic | Local .local/web-format.log and .local/web-build.log |
| Locked backend restore | Exit 0, all seven projects | Local .local/locked-restore.log |
| Backend transitive package vulnerability query | No vulnerable packages reported | [backend-dependency-audit.txt](backend-dependency-audit.txt) |
| Frontend production dependency audit | No known vulnerabilities reported | [frontend-dependency-audit.txt](frontend-dependency-audit.txt) |
| Idempotent deployment SQL on empty isolated database, then repeated | Both runs exit 0; two migration rows and immutable audit trigger verified; database deleted | Deployment artifact .local/publish/admin-migrations.sql |

Tests use synthetic credentials only. No test enrolled MFA on the requested administrator. Expected rejected audit UPDATE/DELETE and duplicate MFA attempts produce EF error logs; assertions verify these rejections. An initially time-dependent replay test was corrected to resend the originally consumed code. SQLCMD requires `-I` (QUOTED_IDENTIFIER ON) for Identity filtered indexes; the final deployment script was exercised with this setting.

## Build and deployment artifacts

Backend target net10.0, local SDK 10.0.405, EF/Identity 10.0.16, local Node 24.24.0, Next 16.5.1. SDK and Node downloads were checked against official release checksums and installed under ignored .local directories; global machine installations were not replaced.

- .local/publish/api/ — final Release API/IIS publish, excluding appsettings.Development.json. No production connection string or credential is embedded.
- .local/publish/admin-migrations.sql — idempotent rollout script; apply with a separate migration identity after backup and review.
- apazone/.next/ — final optimized web build, used by both local Node processes.
- API/AdminProvisioning — separate offline operator project; never serve/publish it inside the API or frontend content root.
- scripts/Start-Admin.ps1, scripts/Verify-Admin.ps1, scripts/dotnet.ps1; .github/workflows/admin.yml. CI workflow is provided but has not been executed on a remote runner.

## Remaining release gates and boundaries

1. Browser/keyboard/viewport acceptance: browser inventory timed out; native Computer Use reported `native pipe unavailable`. No screenshots, visual approval or WCAG compliance claim is made.
2. Actual Windows/IIS staging: valid certificates, private API topology, service supervision, SQL runtime permissions, private DPAPI key ACLs, restart/backup/restore drills and load/monitoring acceptance require the target environment. No public deployment has occurred.
3. General account activation/email delivery, release scanning/moderation, KYC, ledger/payouts and other unimplemented platform modules are outside this working admin slice. Created ordinary users remain unconfirmed until an approved identity-verification flow completes. The UI does not fabricate those workflows.
4. Local SQL is an existing development instance, not a certified production server. Patch and harden the real server before release. Legacy Identity provider/token key columns permit theoretical composite lengths above SQL's index limits; implemented admin token names/providers are fixed and short. Review/cap external-provider key lengths before adding provider flows.

Use [IIS deployment and recovery](../Deployment/IIS.md) for the concrete production configuration. The result is a working independent admin implementation with automated evidence, not a certification that the whole Apazone platform or an untested IIS installation is production-ready.
## Later owner-requested temporary development exception

AdminSecurity:DevelopmentPasswordOnly=true is now enabled in appsettings.Development.json. Development login/reauthentication accepts the password alone, while preserving role, CSRF, audit, stamp, freshness and cookie checks. Password sessions carry amr=pwd, not amr=mfa. Authenticator setup/recovery records are preserved. Set false and restart the API to restore MFA and reject password-only cookies. Production ignores the flag even if explicitly true. The revised security suite passes 65 checks, including explicit Development login/reauthentication and Production MFA enforcement: [admin-development-password.txt](admin-development-password.txt). Frontend wording and optimized build were updated and local servers restarted.