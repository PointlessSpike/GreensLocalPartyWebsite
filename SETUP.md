# Setup guide

This guide covers the current first baseline. It is written for a party or volunteer who can follow detailed instructions to operate a small Linux server. The first release is intentionally not a hosted service: each party owns its server, domain, data, backups, and email account.

The guide does not assume that you already know Docker. The short explanation below is enough to follow the installation. Terms such as Keycloak and OpenID Connect are explained separately in [docs/KEYCLOAK.md](docs/KEYCLOAK.md).

## Requirements

For Docker deployment:

- A Linux server with Docker Engine and the Docker Compose plugin.
- A domain name whose DNS can point to the server.
- TCP ports 80 and 443 available for Caddy.
- At least 1 GB of memory for the website baseline, with additional capacity for future Keycloak or synchronisation services.
- A dedicated SMTP account or relay if the contact form should send email.

For local development:

- .NET 8 SDK.
- Docker is optional.

## Knowledge and responsibility

You do not need to be a professional developer or a Docker specialist. You should be comfortable with:

- Following commands copied from this guide into a terminal.
- Editing a text configuration file without changing its formatting.
- Using a domain registrar to create or change a DNS record.
- Keeping passwords, `.env` files, and backups private.
- Reading a status message or log and reporting it accurately.

You should have access to:

- The server account or hosting provider.
- The domain's DNS settings.
- An email account or SMTP relay if the contact form should send email.
- A secure place to store backups.

You are responsible for the party's personal data, passwords, backups, domain, email provider, and server bill. If nobody in the party can perform these tasks, use a managed hosting arrangement or get technical help before collecting member or contact data.

## Docker in plain language

Docker runs the application in a controlled package called a container. You do not install the application's .NET dependencies directly on the server.

Docker Compose is a small instruction file that starts the website and its supporting services together. The normal commands are:

```bash
docker compose up -d
docker compose ps
docker compose logs
docker compose stop
```

The first command starts the services in the background. The second shows whether they are running. The third shows messages from the services. The last stops them without deleting their data.

Do not run `docker compose down -v` on a real installation unless you intentionally want to delete its database and uploaded files. The `-v` option removes persistent volumes.

## Automated tests

Run the application tests from the repository root:

```bash
dotnet test tests/GreensLocalPartyWebsite.Tests/GreensLocalPartyWebsite.Tests.csproj
```

Run the disposable Docker smoke test when Docker, Compose, and `curl` are available:

```bash
./scripts/compose-smoke.sh
```

The smoke test uses `localhost`, so it is for local validation only. It starts the full Compose stack, checks the HTTPS health endpoint, prints container logs if the check fails, and removes the temporary stack afterward.

## First local run

```bash
dotnet restore
dotnet run
```

The application creates `data/localparty.db` and `storage/uploads/` on first start. Open the URL printed by ASP.NET Core and visit `/healthz`.

## Docker deployment

1. Copy the example environment file:

   ```bash
   cp .env.example .env
   ```

2. Set `PARTY_HOST` to the public hostname. For a local-only test, leave it as `localhost`.
3. Replace `Setup__Token` with a long random value. This protects the first-run wizard before the first administrator exists.
4. Configure SMTP values if contact delivery is required.
5. Start the stack:

   ```bash
   docker compose up --build -d
   ```

6. Check the service:

   ```bash
   curl -fsS https://your-party.example/healthz
   docker compose logs --tail=100 web
   ```

Caddy obtains and renews a certificate automatically when `PARTY_HOST` is a real public hostname and DNS points to the server. Do not expose the website directly on port 8080 in production; the Compose stack keeps it on the internal Docker network.

7. Open `https://your-party.example/Setup?token=your-setup-token` and complete the first-run wizard. Create the first administrator, set the party identity and colours, and provide contact details.
8. Sign in at `/Identity/Account/Login`. The administration dashboard is at `/admin`.

The setup wizard is only active until a configured site and administrator exist. In production, the setup token is required; after completion, `/Setup` redirects to the public homepage.

## Configuration

Docker Compose maps double-underscore environment variables to ASP.NET configuration keys.

| Variable | Required | Purpose |
| --- | --- | --- |
| `ConnectionStrings__LocalParty` | Yes | SQLite database path |
| `PARTY_HOST` | Yes for public HTTPS | Caddy hostname |
| `Smtp__Host` | No | SMTP server |
| `Smtp__Port` | No | SMTP port, normally 587 |
| `Smtp__Username` | No | SMTP username |
| `Smtp__Password` | No | SMTP password |
| `Smtp__EnableSsl` | No | TLS for SMTP |
| `Contact__Recipient` | No | Address receiving contact messages |

Never commit `.env` or put credentials in `appsettings.json`.

## SMTP

SMTP is optional in this baseline. If it is not configured, contact messages are still stored in SQLite and the application logs that delivery is unavailable. Before relying on email:

1. Use a dedicated account or relay with the minimum permissions required.
2. Configure the sender policy required by your provider.
3. Submit a test contact message.
4. Confirm receipt and inspect the container logs.

The application currently uses the visitor's email address as the message sender so that replies are straightforward. Some providers reject this because of sender-domain policy; if that happens, the SMTP implementation should be changed to use a configured sender and `Reply-To`.

## Data, volumes, and backups

The Compose stack stores:

- `party-data`: SQLite database under `/app/data`.
- `party-storage`: uploaded files under `/app/storage`.
- `caddy-data` and `caddy-config`: certificates and Caddy state.

The first baseline does not provide an automated backup command. Back up the database and storage volumes together, and test restoring them before relying on the installation. A simple maintenance window can use:

```bash
docker compose stop web
docker run --rm \
  -v greenslocalpartywebsite_party-data:/source:ro \
  -v "$PWD/backups:/backup" \
  alpine tar czf /backup/party-data-$(date -u +%Y%m%dT%H%M%SZ).tar.gz -C /source .
docker compose start web
```

Replace the volume name with the value shown by `docker volume ls` if Compose has chosen a project prefix. Repeat the process for `party-storage`. Keep backups encrypted and restrict access because contact messages and uploaded files may contain personal data.

## Health checks and logs

`GET /healthz` returns HTTP 200 when the application can reach its database. It is suitable for a reverse proxy or basic uptime monitor, but it does not yet test SMTP, storage writes, Keycloak, Action Network, or backup restore readiness. Administrators can use `/admin` to review the current SMTP configuration status.

Useful commands:

```bash
docker compose ps
docker compose logs -f web
docker compose logs -f caddy
docker compose restart web
```

## Updating

There is no supported automatic update command yet. Until versioned images and migrations are introduced:

1. Back up the database and storage volumes.
2. Read the release notes.
3. Pull the source revision you intend to run.
4. Rebuild and restart:

   ```bash
   docker compose up --build -d
   ```

5. Check `/healthz` and the public homepage.

Do not use an unpinned `latest` image for production. A future release will publish versioned images and provide an update/rollback script.

## Troubleshooting

If the site does not start, inspect `docker compose logs web`. Common causes are an invalid SQLite path, a port already in use, or a malformed SMTP setting.

If HTTPS does not work, check that DNS points to the server, ports 80 and 443 are reachable, and `PARTY_HOST` exactly matches the hostname being used.

If contact messages are not delivered, confirm that they are present in the database, then check SMTP credentials, TLS requirements, sender policy, and the web container log.

## Current limitations

Detailed service diagnostics, automated backups, release updater, Keycloak, and Action Network integration are planned but not yet part of this baseline. They are listed in the main [README](README.md) so that missing functionality is explicit rather than implied.
