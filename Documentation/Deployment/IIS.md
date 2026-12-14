# Independent administration deployment

The admin portal has an independent layout, routes, authentication schemes/cookies, permissions and optional dedicated Node process. Source is shared with the existing Next application; a second frontend repository is not required. Set `APAZONE_ADMIN_ONLY=true` on its process to expose only `/admin/*` and `/api/v1/admin/*`; `/` redirects to `/admin`, developer/public APIs return 404. Security authorization remains in ASP.NET Core, not in this routing filter.

## Build and configuration

- Backend projects target .NET 10. Install a supported .NET 10 SDK and the ASP.NET Core 10 Hosting Bundle on IIS. A verified SDK 10.0.405 is available locally in `.local/dotnet`; `scripts/dotnet.ps1` uses it when present. Production uses a patched .NET 10 runtime and Node 24 LTS. Local Node 24.24.0 was downloaded from nodejs.org and SHA256-checked; it does not replace the machine installation.
- Restore with locked package files, run `scripts/Verify-Admin.ps1`, then publish `API/Apazone` Release. Publish the offline provisioning project separately; never place it in a served directory.
- Build Next with the intended `API_ORIGIN=https://<private-api-host>` in the build environment. This variable is resolved at build time. Run the optimized build with `scripts/Start-Admin.ps1 -Port 3200 -ApiOrigin https://<private-api-host> -NodePath <patched-node.exe>`. Never use `next dev` on a public server.
- API settings: `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__DefaultConnection` (encrypted SQL transport, trusted SQL certificate), `DataProtection__KeyPath` (absolute directory outside the API content root), `AllowedHosts` (actual API hostname). Keep secrets in protected server configuration; no production secret belongs in this repository.
- Production startup rejects a missing/private key path and non-Windows deployment. Keys use application name Apazone and Windows DPAPI for the app identity. Set IIS Load User Profile=true, use a dedicated service identity, grant only that identity the private key-directory ACL, and preserve the key ring across deployments. Use the same identity for the offline recovery utility. DPAPI keys cannot simply be copied to another identity/machine: back up and rehearse the supported restore procedure. Multi-server deployment needs a reviewed shared key-encryption design before scaling out.

## IIS topology

Use two IIS sites: a private HTTPS API site with the ASP.NET Core module and a public HTTPS admin site with URL Rewrite/ARR proxying to Node bound to `127.0.0.1:3200`. The generated API `web.config` is included in `dotnet publish`. A public-site rewrite template is in `templates/admin-site.web.config`. Enable ARR proxying and install valid certificates. Restrict API-site network access to the frontend host and operations network; Node-to-API TLS must validate without disabling certificate validation. Do not mount the API as `/api` child application: its controller routes already contain `/api/v1`.

The browser talks only to the admin HTTPS origin; Next forwards `/api/v1/admin/*` to the private API. Cookies remain host-only. Bind Node to loopback and supervise/restart it as a Windows service with the dedicated identity; configure health checks and log rotation. Use a separate public/Studio Node process without APAZONE_ADMIN_ONLY when required. Front and API HTTPS are required; do not solve redirect loops by trusting arbitrary forwarded headers.

## Database rollout

1. Back up the target SQL database and key ring, and rehearse restoration in staging.
2. Generate/review the idempotent migration SQL using matching EF 10 tooling. Apply with a separate migration identity; API startup never applies migrations. When using SQLCMD, specify `-I -b` so QUOTED_IDENTIFIER is ON and failures stop execution (Identity uses filtered indexes). The generated deployment SQL has been run twice successfully against an isolated empty database.
3. The additive AdminControl migration adds IsDisabled plus admin audit, idempotency, MFA-use and recovery tables. Its SQL trigger rejects UPDATE/DELETE on AdminAudit. Verify the trigger exists after rollout.
4. Runtime SQL identity must not be sysadmin, db_owner, db_ddladmin, schema owner or have ALTER rights. Review `templates/admin-runtime-permissions.sql`; deny UPDATE/DELETE on audit explicitly. The trigger does not defend against a database owner. Ship audit events/backups to an independently controlled immutable destination for privileged-operator tamper evidence.
5. Keep the Windows clock synchronized for time-based authenticator validation. Keep audit records under the approved retention policy. Idempotency records contain a salted password-verifier for create-user request matching, not plaintext passwords; restrict access and prune only records older than the documented retry window (recommended 30 days), through a scheduled DBA job. Expired MFA-use rows are cleared during successful factor verification. Recovery records contain only hashes.
6. Roll back application binaries only when compatible with the additive schema. Do not run AdminControl Down on a live system: it drops security history. Prefer database restore under the approved recovery plan.

## First administrator and recovery

There are no built-in credentials and no public bootstrap endpoint. The existing apazoneadmin account is a development account; its username-only/unconfirmed identity is not silently promoted into production. Verify a real administrator email out of band before production provisioning.

Run the separately published `API/AdminProvisioning` utility with protected process environment settings:

- `ConnectionStrings__DefaultConnection`, `DataProtection__KeyPath`
- `APAZONE_ADMIN_COMMAND=create`, `APAZONE_ADMIN_USERNAME`, `APAZONE_ADMIN_EMAIL`, `APAZONE_ADMIN_EMAIL_VERIFIED=true`
- `APAZONE_ADMIN_PASSWORD` (12+ characters, upper/lower/digit/symbol), `APAZONE_ADMIN_REASON` (ticket/reference, at least 5 characters)

It refuses to modify an existing account, creates only an email-verified root account, hashes the password and appends an offline-operator audit event. It does not enable MFA on the operator's behalf. For a legacy development account without email, MFA setup first asks the owner to supply a valid unused email; it is attached without marking it verified, and the event is audited. At first `/admin/login`, the administrator must scan the locally generated QR in an authenticator app, confirm a six-digit code and save ten one-use recovery codes. No third-party QR service receives the key. Maintain a second separately controlled root account, each with its own MFA and securely held recovery codes.

Lost authenticator: use an unused recovery code, then generate fresh recovery codes from account security. Lost authenticator and all recovery codes: an authorized server operator must verify identity out of band and execute the offline utility with `APAZONE_ADMIN_COMMAND=reset-mfa`, target username, reason and `APAZONE_ADMIN_RESET_APPROVAL=RESET-MFA:<username>`, using the API identity/key ring. This explicitly resets the target root's MFA, invalidates recovery codes and all sessions and records the operator event. Next login requires fresh MFA enrollment. Never add a web-accessible bypass or reset database tokens by hand. Clear temporary environment secrets after the process.

## Acceptance and monitoring

- Validate health/readiness, trusted TLS, cookie Secure/HttpOnly/SameSite Strict, CSRF, role restrictions, replay protection, concurrent changes and restart/session behavior against staging. Use `API/Tests/admin-web-smoke.mjs` against the dedicated admin process; it checks production CSP nonce handling and host isolation.
- Admin session absolute lifetime is 20 minutes; enrollment is 5 minutes. Writes require MFA age <=5 minutes. Permission/security-stamp checks query SQL on every request and again inside serialized mutation transactions. Disable/role/revoke/unlock operations rotate the security stamp.
- Four roles: Admin (all), UserAdmin (ordinary-user operations), Moderator (publisher/app metadata read), Auditor (audit read). UserAdmin cannot alter platform staff. Nobody changes their own role/status. Mutation APIs require a reason, If-Match and UUID Idempotency-Key. Passwords, MFA keys and recovery codes are excluded from audit payloads.
- Alert on repeated auth.login_failed/auth.mfa_failed, unusual privileged role changes, operator.reset-mfa and increasing HTTP 401/403/429/5xx. Include trace identifiers; never log auth request bodies, passwords, cookies, QR secrets or recovery responses. Auth events are stored, but external alert delivery is an operations integration.
- Browser/keyboard/viewport acceptance, IIS restart/restore and load acceptance still need staging evidence. The browser and native desktop tools are unavailable in this workspace; no visual acceptance is claimed.

## Scope

Ready-to-deploy code covers administration of the models that exist: users, platform roles/sessions, publisher/app metadata and audit. New ordinary users remain email-unconfirmed; activation/email delivery must use an approved account verification flow before they can sign in to Production. Release scanning/moderation decisions, KYC, finance, payouts, notifications and native apps do not exist yet and have no misleading action buttons. This does not certify the entire Apazone platform as production-ready. Public deployment has not been performed.
## Temporary local development exception (2026-12-14)

At the owner's request, `AdminSecurity:DevelopmentPasswordOnly=true` is enabled in appsettings.Development.json. It permits privileged users to log in and reauthenticate with their password in Development only. Sessions carry amr=pwd, never a false MFA claim; role, CSRF, audit, stamp and freshness controls still apply. Authenticator secrets/recovery codes are not removed. Production ignores this flag even if explicitly true, and rejects password-only admin cookies. Set the flag false and restart the API to restore mandatory MFA locally; existing password-only cookies are then rejected. This exception is not a production deployment setting.