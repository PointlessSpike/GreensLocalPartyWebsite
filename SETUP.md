# Local setup

## Download the repository

Install Git if it is not already installed, then clone the repository and
change into its directory:

```bash
git clone https://github.com/PointlessSpike/GreensLocalPartyWebsite.git
cd GreensLocalPartyWebsite
```

Run the remaining commands in this directory. If you downloaded the repository
as a ZIP file instead, extract it and change into the extracted directory.

1. Copy the example configuration:

   ```bash
   cp .env.example .env
   ```

2. Edit `.env` and set:

   - `PARTY_NAME` and `PARTY_SHORT_NAME`
   - `KEYCLOAK_ADMIN_USERNAME` and `KEYCLOAK_ADMIN_PASSWORD`
   - Optional `KEYCLOAK_SMTP_*` settings if email verification and password
     reset emails should be delivered

   Users can register themselves through the Keycloak login page. New
   registrations receive the `Member` role automatically.

3. Start the website and Keycloak:

   ```bash
   docker compose up -d --build
   ```
If the above isn't recognised, run:
```bash
sudo apt install docker-compose-v2
```
Then run the command again.

If you see "permission denied while trying to connect to the Docker daemon socket" run:
```bash
sudo usermod -aG docker "$USER"
newgrp docker
```
Then re-run.

The first startup imports the `local-party` Keycloak realm and creates the
configured bootstrap admin account. Sign in at
`http://localhost:8081/admin` with those credentials, then create a new user
in the `master` realm:

1. Open **Users > Add user** and create the permanent administrator.
2. Set its password under **Credentials**, leaving **Temporary** disabled.
3. Under **Role mapping**, assign the `admin` realm role.
4. Sign out, verify the new account, and delete the bootstrap account.

The bootstrap account may show Keycloak's temporary-admin marker. That is
expected and it is only intended for this initial setup.

Website administrators must have the `Admin` realm role in the `local-party`
realm. The separate `admin` role in the `master` realm only administers
Keycloak itself.

Administrators can edit the homepage, Policies, Volunteer, and Donate pages
through the **Site content** navigation item. This content is stored in the
local database, so application updates do not replace it. Contact and
Committee remain structured pages managed through their existing workflows.

Donation details are edited through **Site content > Donate**. This keeps
payment links, bank details, cheque addresses, and any legal wording in the
party's content database rather than in environment variables.

Realm imports apply only when the Keycloak data volume is first created. For
an existing installation, enable **User registration** in the `local-party`
realm's **Realm settings > Login** page and ensure `Member` is the default
realm role.

## Preparing ward boundary data

The Ward data page accepts a GeoJSON `FeatureCollection`. Each feature must
have a ward name in one of these properties, checked in this order:
`ward`, `ward_name`, `name`, or `code`. Polygon and MultiPolygon geometries
must use longitude/latitude coordinates in WGS 84 (EPSG:4326).

For Milton Keynes, the supplied example file is included in the repository at:

```text
examples/ward-data/mk-wards.geojson
```

It was created from the Local Government Boundary Commission for England
(LGBCE) 2026 ward-boundary shapefiles. The same process can be used for
another local party:

1. Download the latest official ward-boundary dataset from the relevant
   boundary commission or the ONS Open Geography Portal. For UK-wide
   boundaries, the ONS ArcGIS Feature Service is:
   <https://services1.arcgis.com/ESMARspQHYMw9BZ9/arcgis/rest/services/WD_DEC_2026_UK_BFE/FeatureServer>.
   Prefer the dataset for the relevant election year and retain the licence
   and attribution information.
2. Select only the local authority area needed by the party. In QGIS, open
   the downloaded shapefile, filter by the local-authority field, and export
   the selected features as **GeoJSON** with CRS **EPSG:4326 - WGS 84**.
3. Ensure each exported feature has a usable ward-name property. If the
   source uses a different field name, rename it to `ward` during export or
   edit the GeoJSON properties.
4. Validate that the result is a `FeatureCollection` containing Polygon or
   MultiPolygon features, then upload it under **Candidates admin > Ward
   data**.

The existing MK file can also be regenerated with GDAL after downloading the
source shapefile:

```bash
ogr2ogr -f GeoJSON \
  -t_srs EPSG:4326 \
  mk-wards.geojson \
  downloaded-wards.shp \
  -where "ward_name IN ('Bletchley South', 'Tattenhoe')"
```

Replace the input filename, filter, and ward list for the target area. If the
source contains all wards nationally, filter it before uploading so the file
contains only the party's local authority.

