# ADR 0001 — Backend architecture and repository layout

Date: 2026-12-13. Status: accepted by owner in chat.

The owner replaced the proposed NestJS/PostgreSQL backend with ASP.NET Core, Clean Architecture, CQRS, SQL Server, IIS and Mediator. Existing net8.0 projects are retained. The Mediator pattern is implemented with MediatR 12.4.0, already available locally; no paid services are provisioned.

Domain is independent. Application references Domain and MediatR. Infrastructure references Application and implements SQL Server persistence with EF Core. The existing Apazone Web API is the composition root. The initial command handlers share atomic SaveChanges transactions for app, audit and outbox records.

Locations: API/ for backend; apazone/ for website and Studio; Android/ for Android; IOS/ for iOS. The original source document's apps/* paths are conceptual mappings, not additional repository roots. Mobile source implementation follows web/backend modules as requested.

CQRS uses one database; no event sourcing or second authentication/ledger system. Identity provides the initial development email/password session flow. OTP, MFA, verified publisher onboarding and production registration are not complete. Outbox records are durable but have no dispatcher yet; no event delivery is claimed.