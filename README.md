# Greens Local Party Website

A self-hosted, configurable website platform for local UK Green parties. It is designed to give a local party a small, understandable deployment that does not require Azure, Google Workspace, or a managed SaaS account.

This repository is the new product line. It is intentionally separate from the existing MK Greens website so that the reusable platform can be redesigned, tested, and released without changing the production system.

## Features

### Public website

- Responsive public homepage with configurable starter content.
- About, getting involved, privacy, news, events, and contact pages.
- Upcoming events ordered by date.
- Latest news ordered by publication date.
- Contact form with validation and anti-forgery protection.
- Contact submissions saved locally before email delivery is attempted.
- Friendly response when SMTP is unavailable, so a failed email does not lose the enquiry.
- Standard ASP.NET Core error handling and container logging.

### Administration

- Locked first-run setup wizard for the party identity and first administrator.
- Local ASP.NET Identity authentication with an `Admin` role.
- Administrator dashboard with content counts and SMTP status.
- Party name, short name, description, colours, contact details, social links, logo, and favicon settings.
- News create, edit, list, and delete screens.
- Event create, edit, list, and delete screens.
- Contact-message inbox for reviewing saved enquiries.
- Authenticated administration routes under `/admin`.
- Logout through the standard ASP.NET Identity UI.

### Self-hosted operation

- ASP.NET Core 8 MVC application.
- SQLite database stored on a persistent volume.
- Local filesystem storage under a persistent uploads volume.
- No dependency on SQL Server, Azure Blob Storage, Azure Communication Services, Google Drive, Google Sheets, Application Insights, or Sentry.
- Docker image built from the repository with a small ASP.NET runtime image.
- Docker Compose deployment with persistent named volumes.
- Included Caddy reverse proxy for HTTP and HTTPS termination.
- `/healthz` endpoint for basic readiness monitoring.
- Configuration through environment variables, with a safe `.env.example`.

### Email

- Optional SMTP delivery for contact submissions.
- Supports authenticated SMTP and TLS.
- Mail delivery is deliberately not self-hosted by the application; parties can use their existing mail provider or a separate SMTP relay.
- Contact submissions remain in the local database when SMTP is not configured.

### Data and storage

- Database and uploads are separate persistent volumes.
- Upload storage is abstracted behind `IFileStorage`, so a later storage provider can be added without changing controllers.
- Content is represented by database models rather than a cloud-specific API.
- The application creates its data directories on startup and creates the initial SQLite schema automatically for this baseline.

## Deliberately excluded from this release

The following are not copied from the MK Greens production application:

- CampaignOps, canvassing, leafletting, campaign addresses, marked-register imports, and election campaign operations.
- MK-specific branding, wards, boundaries, election results, people, images, addresses, contact details, and sample data.
- Google Drive, Google Sheets, and Google service-account credentials.
- Azure Blob Storage, Azure Communication Services, Azure infrastructure, Application Insights, and Sentry.
- Keycloak and Action Network synchronisation.
- Production deployment scripts, Terraform state, deployment keys, secrets, generated build output, and private Git history.

The following are intentional next steps rather than hidden features:

- Detailed diagnostics for database, storage, SMTP, reverse proxy, and optional integrations.
- Database migrations and a supported PostgreSQL deployment for larger installations.
- Optional Keycloak and Action Network services.
- Automated backup, update, rollback, and smoke-test commands.

## Repository layout

```text
Controllers/       Public MVC controllers
Data/              Entity Framework Core database context
Models/            Public content and contact models
Services/          Local storage and SMTP abstractions
Views/             Razor views
wwwroot/           CSS and static assets
Dockerfile         Production container build
docker-compose.yml Local deployment with Caddy
Caddyfile          Reverse-proxy configuration
SETUP.md           Installation and configuration guide
docs/              Architecture and operations documentation
```

## Quick start

For local development:

```bash
dotnet restore
dotnet run
```

For Docker:

```bash
cp .env.example .env
docker compose up --build
```

Read [SETUP.md](SETUP.md) before exposing an installation to the public internet. The setup guide covers prerequisites, environment variables, SMTP, HTTPS, volumes, backups, health checks, troubleshooting, and the current limitations of this first baseline.

The planned Keycloak design is described in [docs/KEYCLOAK.md](docs/KEYCLOAK.md). It is explicitly marked as planned because the current release uses local accounts.

## Testing

Run the automated tests with:

```bash
dotnet test tests/GreensLocalPartyWebsite.Tests/GreensLocalPartyWebsite.Tests.csproj
```

The test project covers SQLite contact-message persistence, the no-SMTP contact path, local file storage, and the application health endpoint. Run the Docker smoke test on a disposable host with Docker, Compose, and `curl` installed:

```bash
./scripts/compose-smoke.sh
```

The smoke test starts the Compose stack, waits for `https://localhost/healthz`, prints logs on failure, and removes the test containers and temporary `.env` file.

## Development status

This is an early, working platform baseline rather than a finished product. The public website, first-run setup, local administration, and deployment path are intentionally small so that the upgrade and data-protection model can be established before specialised modules are added.

Contributions should preserve the provider-independent core and should not reintroduce a mandatory cloud service for functionality that can be provided locally.

## Licence

The application is licensed under the GNU Affero General Public License, version 3 or later. Party content, logos, uploaded files, configuration, and personal data are not included in the application licence.
