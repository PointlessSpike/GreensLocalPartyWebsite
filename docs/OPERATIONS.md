# Operations

## Deployment

Use the Compose deployment described in [SETUP.md](../SETUP.md). Keep `.env`, Docker volumes, and backups outside the Git working tree.

## Monitoring

Monitor:

- `/healthz` for application readiness.
- Caddy logs for certificate and proxy errors.
- Web container logs for application and SMTP failures.
- Available disk space for SQLite, uploads, and Caddy certificates.

The current health endpoint is intentionally conservative. It confirms database reachability but does not claim that optional services are healthy.

## Backups

Back up the application database and uploads together. Keep at least one backup away from the server. Restrict backup access because contact messages and uploaded files can contain personal data.

Restoration should be tested on a separate directory or server before an incident. A backup that has never been restored should not be treated as verified.

## Upgrades

Until a release updater exists, upgrades are manual:

1. Read release notes.
2. Make and verify a backup.
3. Deploy the chosen source revision.
4. Rebuild and restart the Compose stack.
5. Check `/healthz`, the homepage, contact form persistence, and Caddy HTTPS.

Database schema changes must be introduced with explicit EF Core migrations before they are used by application code. Do not rely on `EnsureCreated` once the first production schema is established.

## Incident response

If the application is unhealthy:

1. Check `docker compose ps`.
2. Read recent web and Caddy logs.
3. Check disk space and volume mounts.
4. Confirm the database file is present and writable.
5. Restore the last known-good backup or source revision if necessary.

Do not delete the data or storage volumes while troubleshooting.

## Planned operational improvements

- Versioned container images.
- A single backup and restore command.
- A tested update and rollback command.
- Structured logs.
- Admin diagnostics for SMTP, storage, reverse proxy, optional identity, and Action Network services.
- Automated database migration checks.
