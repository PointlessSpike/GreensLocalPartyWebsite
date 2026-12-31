# Architecture

Each party runs an independent installation. The website uses an ASP.NET Core
MVC application, SQLite, local persistent file storage, and a Keycloak
container. The website and Keycloak data are kept in separate Docker volumes.

The application database stores operational records and editable site content.
Uploaded photos and ward files are stored under `/app/storage` and exposed
through `/uploads`. The `SiteContent` records for `home`, `policies`,
`volunteer`, and `donate` allow content to survive application updates without
editing Razor views.

Keycloak is the authentication authority. The `local-party` realm provides
the `Admin`, `Member`, `Candidate`, and `CandidateSelectionTeam` roles. The
website mirrors signed-in users and roles into its local database for legacy
workflows that require local user records.

Contact and Committee remain structured application features. Events, news,
candidates, elections, reports, and nomination workflows are also stored in
the application database and edited through their dedicated screens.
