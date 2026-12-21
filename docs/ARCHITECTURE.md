# Architecture

## Product boundary

This repository contains one local-party website application and its deployment support. It is not a multi-tenant hosted service. Each party runs its own installation with its own database, uploaded files, domain, administrator accounts, and backups.

The existing MK Greens website is a separate application and is not a deployment dependency.

## Runtime components

The current Compose deployment contains:

1. `web`: ASP.NET Core MVC application.
2. `caddy`: reverse proxy and HTTPS termination.

The application uses SQLite for the first baseline and stores uploaded files on the local filesystem. The data and storage paths are mounted as persistent Docker volumes.

Keycloak and Action Network synchronisation are planned optional services. They are deliberately not required by the core website. See [KEYCLOAK.md](KEYCLOAK.md) for the planned identity integration and its operational requirements.

## Application layers

- MVC controllers provide public pages and contact handling.
- Entity Framework Core provides database access through `LocalPartyDbContext`.
- `IFileStorage` isolates uploads from the local filesystem implementation.
- `IEmailSender` isolates contact delivery from the SMTP implementation.
- Health checks expose a small operational contract at `/healthz`.
- ASP.NET Identity provides local administrator accounts and the `Admin` role.
- The setup wizard creates the first administrator and singleton site settings record.

The abstractions are intentionally small. They allow PostgreSQL, object storage, a different mail provider, or richer diagnostics to be added later without making the public controllers provider-specific.

## Data model

The current baseline contains:

- `EventItem`
- `NewsItem`
- `ContactMessage`
- `SiteSettings`
- ASP.NET Identity tables for local accounts, roles, claims, and sessions.

Content is edited through authenticated administration controllers. The setup wizard is the only unauthenticated write flow and becomes unavailable once site settings are configured.

## Security boundaries

- Secrets are supplied through environment variables and excluded from Git.
- The website is not exposed directly by the Compose file; Caddy is the public entry point.
- Contact form posts use ASP.NET Core anti-forgery protection.
- Administration controllers require the `Admin` role.
- Uploaded filenames are reduced to safe basenames and prefixed with a generated identifier.
- Contact message data must be included in the party's backup and retention policies.

Before adding administration, implement authentication and authorisation before exposing any write operation for party settings or content.
