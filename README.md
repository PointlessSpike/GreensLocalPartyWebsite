# Greens Local Party Website

A self-hosted, configurable website for local Green parties. Each party runs
its own Docker Compose installation with local SQLite data, local file
storage, and Keycloak authentication.

## Features

- Configurable party name, colours, and description.
- Keycloak sign-in with local-party roles.
- Database-backed events, news, candidates, elections, reports, and committee
  records.
- Site content editor for the homepage, Policies, Volunteer, and Donate pages.
- Admin-only ward boundary and postcode data uploads.
- Candidate postcode lookup using uploaded data first, with `postcodes.io` as a
  fallback.
- Local uploads and persistent Docker volumes.
- Optional SMTP email verification and password resets.

## Quick start

```bash
cp .env.example .env
# Edit .env and set the party and Keycloak bootstrap settings.
docker compose up -d --build
```

Read [SETUP.md](SETUP.md) before using the site publicly. It covers Keycloak
administration, SMTP, content editing, ward data, backups, and deployment
operations.

## Repository layout

```text
Controllers/       MVC controllers
Models/            EF Core data models
Services/          Local storage and email services
Views/             Razor views
wwwroot/           CSS, JavaScript, and static assets
examples/          Example ward data
keycloak/          Realm import and theme
docker-compose.yml Local website and Keycloak deployment
SETUP.md           Installation and configuration guide
docs/              Architecture, identity, and operations notes
```

Contact and Committee are intentionally structured pages. The homepage,
Policies, Volunteer, and Donate pages are editable through **Site content**.
