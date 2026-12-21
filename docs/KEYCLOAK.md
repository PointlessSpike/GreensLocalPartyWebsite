# Keycloak integration guide

## Status

Keycloak is **not included in the current first release**. The website currently uses local ASP.NET Identity accounts stored in its application database.

This document describes the planned integration so that the deployment shape and configuration requirements are clear before Keycloak is added. Do not follow these instructions as if they were supported by the current application.

## What Keycloak would provide

Keycloak would be an optional sign-in service for parties that need:

- One place to manage administrator and volunteer accounts.
- Multi-factor authentication.
- Password reset and account-recovery workflows outside the website.
- Single sign-on for the website and a future Action Network synchronisation worker.
- Groups and roles that can be shared with other party applications.

Parties that do not need these features should continue using the built-in local login. Keycloak adds another service, another database, another backup responsibility, and another upgrade path.

## Knowledge required

The planned setup should be possible for a technically confident volunteer who can follow instructions, but it does require:

- Basic command-line use: opening a terminal, changing directory, and copying and editing a file.
- Basic understanding of a domain name and DNS records.
- Ability to log in to the party's server provider.
- Ability to keep passwords and backup files private.
- Ability to read a service log and copy an error message when asking for help.

It should **not** require prior knowledge of Docker, Kubernetes, Java, OAuth, OpenID Connect, or database administration. The final installer should explain those concepts briefly and provide the commands needed.

## Important terms

### Docker Compose

Docker Compose starts several related containers together. A container is a packaged process with the files it needs to run. In this deployment:

- The website would be one container.
- Keycloak would be another container.
- Keycloak's database would be another container.

The containers share a private Docker network. They are not three separate servers that volunteers need to configure individually.

### Realm

A Keycloak realm is an isolated collection of users, groups, clients, and sign-in settings. Each party installation should have its own realm. Never share a realm between unrelated parties.

### Client

A client represents an application that uses Keycloak for sign-in. The website would have one confidential OpenID Connect client.

### Redirect URI

After a user signs in, Keycloak sends the browser back to the website. The redirect URI is the exact address that Keycloak is allowed to use. It must use the real HTTPS hostname and must not contain a wildcard.

## Planned deployment shape

The standard Compose deployment would contain:

1. The local-party website.
2. Keycloak.
3. A PostgreSQL database used only by Keycloak.
4. Caddy, which provides HTTPS.
5. Optional Action Network synchronisation.

The application database and Keycloak database should remain separate. Keycloak's database must have its own persistent volume and backup schedule.

Keycloak should not be exposed directly on a public port. Caddy should publish a dedicated hostname such as:

```text
login.example-green-party.org
```

The website can then use:

```text
https://login.example-green-party.org/realms/local-party
```

as its OpenID Connect authority.

## Planned configuration

The eventual `.env` file will contain values similar to these. The exact names may change before implementation:

```text
KEYCLOAK_HOST=login.example-green-party.org
KEYCLOAK_DB_NAME=keycloak
KEYCLOAK_DB_USER=keycloak
KEYCLOAK_DB_PASSWORD=<long-random-password>
KEYCLOAK_ADMIN_USERNAME=admin
KEYCLOAK_ADMIN_PASSWORD=<long-random-password>
KEYCLOAK_REALM=local-party
KEYCLOAK_CLIENT_ID=local-party-website
KEYCLOAK_CLIENT_SECRET=<generated-client-secret>
KEYCLOAK_AUTHORITY=https://login.example-green-party.org/realms/local-party
```

Do not use these literal placeholder values. Store the real `.env` file outside Git and restrict access to the server administrators.

## Planned Keycloak setup

When supported by the application, the setup process should be:

1. Point the Keycloak hostname DNS record at the server.
2. Start the Compose stack with a strong database password and bootstrap administrator password.
3. Open the Keycloak administration address over HTTPS.
4. Create the party's dedicated realm.
5. Create the website client as an OpenID Connect confidential client.
6. Set the client redirect URI to:

   ```text
   https://your-party.example/signin-keycloak
   ```

7. Set the post-logout redirect URI to:

   ```text
   https://your-party.example/
   ```

8. Add the website client ID, secret, and authority to the website configuration.
9. Create a test user with an email address.
10. Sign in to the website and confirm that the local administrator or linked account receives the expected role.
11. Test sign-out, password reset, and MFA before inviting other users.
12. Remove or disable the bootstrap Keycloak administrator account after creating named administrators.

The final implementation must provide a setup wizard that creates or validates these settings rather than requiring volunteers to edit several unrelated files.

## Account and role mapping

The intended model is:

- Keycloak owns passwords, MFA, and account lifecycle.
- The website owns local profile data and website-specific permissions.
- The `Admin` role grants access to the website administration area.
- Keycloak groups may later map to website roles such as `Editor` or `Volunteer`.
- The website must link an incoming Keycloak account by a stable identifier, not only by an email address that may later change.

The first Keycloak release should keep role mapping small and explicit. It should not automatically grant administrator access to every Keycloak user.

## Action Network synchronisation

Action Network synchronisation is a separate optional worker. It should use a dedicated Keycloak service account or client with only the permissions it needs. It should not use the main Keycloak administrator password.

The worker should:

- Read people from Action Network.
- Create or update users in the party realm.
- Apply only explicitly configured group mappings.
- Record sync state and errors.
- Never delete users or remove unmanaged groups without an explicit policy.

The worker's API token and Keycloak client secret must be stored as server secrets, not in the repository or a public party settings screen.

## HTTPS and proxy requirements

OpenID Connect sign-in should not be used over plain HTTP outside local development. Before enabling Keycloak:

- The website hostname must have a valid HTTPS certificate.
- The Keycloak hostname must have a valid HTTPS certificate.
- Caddy must forward the original HTTPS scheme to both applications.
- The configured authority, redirect URI, and browser address must use the same hostnames exactly.
- The server clock must be correct.

Many sign-in failures are caused by an incorrect hostname, redirect URI, or proxy scheme rather than by a bad password.

## Backups and upgrades

Back up both:

- The website database and uploads.
- The Keycloak PostgreSQL database and realm configuration.

A website backup without its Keycloak data may leave users unable to sign in. Keycloak and PostgreSQL versions should be pinned and upgraded deliberately. Read the release notes before upgrading either service.

## Troubleshooting checklist

When sign-in fails, check in this order:

1. Can the browser open the Keycloak HTTPS hostname?
2. Does the authority URL contain the correct realm name?
3. Does the client redirect URI exactly match the website address?
4. Are the website and Keycloak clocks correct?
5. Do the website and Keycloak logs show the same hostname?
6. Is the client secret current?
7. Is the test user enabled and assigned the expected group or role?
8. Was the user linked to the correct local account?

Do not paste client secrets, passwords, reset links, or access tokens into an issue or support request.
