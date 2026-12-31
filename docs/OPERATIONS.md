# Operations

## Start and update

```bash
docker compose up -d --build
docker compose ps
curl http://localhost:8080/healthz/live
```

Before an update, back up the website database, uploads, and Keycloak data.
After an update, check the health endpoint, sign-in, public pages, uploads,
and the admin workflows.

## Persistent data

The Compose deployment uses separate named volumes for:

- `website-data`: SQLite database.
- `website-storage`: candidate photos, committee photos, and ward uploads.
- `website-keys`: ASP.NET data-protection keys.
- `keycloak-data`: Keycloak realm and user data.

Do not use `docker compose down -v` on a live installation unless destroying
all application and identity data is intentional.

## Ward data

Upload a GeoJSON `FeatureCollection` through **Candidates admin > Ward data**.
The file must use WGS 84 longitude/latitude coordinates and provide a ward
name in `ward`, `ward_name`, `name`, or `code`. An optional postcode CSV is
used before the `postcodes.io` fallback.

## Troubleshooting

Check container status and logs:

```bash
docker compose ps
docker compose logs --tail=200 website
docker compose logs --tail=200 keycloak
```

If uploaded files return 404, confirm that the website storage volume is
mounted and that the upload path is under `/app/storage`. If role changes do
not appear, sign out and sign in again to obtain a new token.
