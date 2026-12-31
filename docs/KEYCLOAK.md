# Keycloak

Keycloak is required by the current deployment. Docker Compose starts it on
the internal service name `keycloak`; the browser-facing development URL is
`http://localhost:8081`.

The realm import creates the `local-party` realm, the website client, the
standard party roles, self-registration settings, and the role claim mapper.
Realm import only applies when the Keycloak data volume is first created.

For first-time setup:

1. Sign in to `http://localhost:8081/admin/` with the bootstrap credentials
   from `.env`.
2. In the `master` realm, create a permanent administrator and assign the
   master `admin` role.
3. In the `local-party` realm, assign website users the `Admin` role as
   required.
4. Verify the permanent account, then remove the bootstrap account.

Website administration and Keycloak administration are separate. The
`master` realm `admin` role administers Keycloak; the `local-party` realm
`Admin` role grants access to website administration.

For an existing installation, change realm settings in the Keycloak console
rather than expecting a later realm import to overwrite them. Back up the
Keycloak volume and the website data/storage volumes together.
