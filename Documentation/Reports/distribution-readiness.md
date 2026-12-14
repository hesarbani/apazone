# Admin curation, demo catalog and anonymous download delivery

Date: 2026-12-14 (Asia/Tehran). Status: implemented and running locally. This report does not certify an unconfigured production installer pipeline or an untested IIS installation.

## User-facing locations

- Public store: http://127.0.0.1:3100 — 30 clearly labeled demo listings, search and pagination.
- Example details: http://127.0.0.1:3100/apps/7420fd27-9c12-481d-8a76-03a363e0c06d
- Example download page: http://127.0.0.1:3100/apps/7420fd27-9c12-481d-8a76-03a363e0c06d/download
- Administrator creation: http://127.0.0.1:3200/admin/apps/new
- Administrator app/version management: http://127.0.0.1:3200/admin/apps

Published details and download pages render without an account. Download buttons deliver the file without registration. The 30 examples share ONE generated PNG; they are not thirty distinct installers or real applications. Cards, details and download pages explicitly identify them as fictitious tests. The requested administrator's password/MFA setup and the temporary Development password-only setting were preserved.

## Implemented behavior

Admin can upload private artifacts or register a direct HTTPS download URL from a configured exact-host allowlist. Publication includes version, original developer, source, license, checksum, size and review reason. Uploaded checksums and sizes are computed server-side. Installer uploads are blocked unless ClamAV is configured and returns an explicit clean response; only Development permits clearly labeled PNG test files. The application does not fetch arbitrary external URLs or pretend to have scanned external downloads.

Only Admin has apps:write. Permission/stamp/freshness checks, CSRF, UUID idempotency, SQL rowversion matching and a serializing publication lock protect writes. Release replacement preserves history and exactly one active release. Metadata, release, audit/outbox and idempotency records commit atomically. Curated publisher lookup is scoped to the current administrator's Owner membership; another tenant cannot capture imports by using the same display name.

Artifacts are kept under opaque keys outside served directories. Local download uses attachment disposition, content-derived ETags and byte ranges; an If-Range mismatch causes a complete current response. A revoked app disappears from public catalog/details/download immediately for new requests. Counts measure authorized download requests, including ranges/retries, not completed downloads or installations. Production rejects demo uploads and excludes demo content even if the development rows are accidentally carried over.

## Observed verification

| Check | Result | Evidence |
| --- | --- | --- |
| Admin security plus upload/publication/download, source policy, tenant ownership, resume, replacement/revocation and Production demo/storage guards | 95 passed against a new isolated SQL database, then database/file cleanup | [distribution-security.txt](distribution-security.txt) |
| Existing domain/SQL/publisher isolation | 22 passed | [distribution-foundation.txt](distribution-foundation.txt) |
| Live website anonymous catalog/details/download pages and byte/hash checks for all 30 PNGs | 37 passed | [demo-downloads.txt](demo-downloads.txt) |
| Existing website/Studio HTTP regression through Next proxy | 26 passed | [distribution-http.txt](distribution-http.txt) |
| Dedicated admin routing/CSP/session isolation | 18 passed | [distribution-admin-web.txt](distribution-admin-web.txt) |
| Total functional/security assertions | 198 passed | Five reports above |
| Updated typed OpenAPI contract, TypeScript and optimized frontend build | Exit 0; new public/admin routes included | API/contracts/openapi.json, generated TS and .local/distribution-web-build.log |
| Final Release API publish | Exit 0 | .local/distribution-publish.log |
| Current idempotent deployment SQL, including three migrations | Both runs succeeded against an empty isolated SQL database; all three history rows and distribution tables checked; test DB removed | .local/publish/admin-migrations.sql |

An early API-only invocation of the live website smoke script downloaded the PNGs but then tried frontend pages on the API port; this was a test invocation mismatch. The final complete 37-check run used the actual website on 3100. Expected malformed upload/scanner-unconfigured/audit-mutation rejections are not production antivirus successes. The tenant-name regression initially had a test-local variable conflict, corrected before the final 95-check successful run. No skipped assertion is counted as a pass.

## Files and image provenance

- [Demo PNG](../../assets/demo/apazone-demo.png), copied also to apazone/public/demo/apazone-demo.png for previews. Private download copy is staged under .local/artifacts with metadata in SQL. All 30 reference the same immutable artifact.
- Generated using built-in `image_gen` (not CLI). Final prompt: “Use case: stylized-concept. Create one square polished raster illustration to use as an explicitly fictional software sample download in the Persian Apazone app store. A luminous purple and lilac floating cube assembled from softly rounded modular blocks, subtle cyan accents, dark plum gradient background, clean modern 3D studio render, centered composition, no text, no letters, no watermark, no real brand logos. This is a demo asset, not a real application icon. 1024x1024.”
- API/Domain/Distribution, API/Application/Distribution, API/Infrastructure/Distribution and API/Apazone/Controllers/DistributionController.cs implement the new flow.
- Migration: 20261214094026_StoreDistribution; applied additively to Apazone_Development.
- API/AdminProvisioning/DemoSeeder.cs implements explicit, repeatable Development-only sample seeding; .local/demo-catalog.json records the 30 page/download URLs.
- apazone/src/app/apps/[id] and download/page.tsx implement public server-rendered pages; components/admin/store-editor.tsx implements upload/link publication. These remain in the SAME Next build as the existing site/admin, with separate runtime host isolation.

## Boundaries

Actual production private-storage ACLs/backups, ClamAV daemon/signature freshness, TLS/IIS request limits, load acceptance and browser/keyboard/viewport acceptance remain environment gates. No browser visual pass, real antivirus success, installer signature/package-identity validation, automatic external mirroring, iOS distribution or update protocol is claimed. External byte size/hash/license metadata must be reviewed at its source. General developer release/review automation, finance and native clients remain outside this slice.

For deployment details, limits, source configuration and reseeding instructions, read [Distribution.md](../Deployment/Distribution.md). Keep production environment enabled; the PNG demo path and temporary local password-only exception are not production settings.