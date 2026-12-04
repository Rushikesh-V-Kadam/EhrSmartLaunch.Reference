# EhrSmartLaunch.Reference

Reference implementation for the EHR team: the **DTR SMART App Launch** on the EHR side, on the three Oracle tables
`PA_SMART_CLIENT`, `PA_SMART_LAUNCH` and `PA_SMART_AUTH_CODE`. It goes with:

- `PayerGatewayWebAPI - DTR SMART Launch API Specification.docx` (fields and rules)
- `PayerGatewayWebAPI - DTR SMART App Launch Explained.docx` (how the pieces fit)
- `PayerGatewayWebAPI - DTR SMART Launch Tables Guide.docx` (every column, every SQL statement)

> **Status: not compiled or run.** It was written without access to the .NET SDK or NuGet. Build it, fix any
> compile issue, and test it against a test Oracle schema and your IdP before you copy code into the EHR application.

## What is where

| Endpoint | Code | Tables |
|---|---|---|
| A1 `POST /api/prior-auth-data/smart-launches` | `Controllers/SmartLaunchesController.cs`, `Services/SmartLaunchService.cs` | INSERT `PA_SMART_LAUNCH` |
| S1 `GET /smart/authorize` | `Controllers/SmartAuthorizeController.cs`, `Services/AuthorizeService.cs` | SELECT `PA_SMART_CLIENT`, SELECT + UPDATE `PA_SMART_LAUNCH` |
| S2 `GET /smart/idp-callback` | `Controllers/SmartAuthorizeController.cs`, `Services/AuthorizeService.cs` | INSERT `PA_SMART_AUTH_CODE` |
| S3 `POST /smart/token` | `Controllers/SmartTokenController.cs`, `Services/TokenService.cs` | SELECT `PA_SMART_CLIENT`, DELETE...RETURNING `PA_SMART_AUTH_CODE`, SELECT `PA_SMART_LAUNCH` |
| S4 `GET /smart/jwks` | `Controllers/SmartJwksController.cs`, `Services/TokenSigningService.cs` | none |
| Data access | `Data/*Repository.cs` (ADO.NET, Oracle.ManagedDataAccess.Core, bind by name) | |
| Tables | `Database/01_smart_tables.sql` | |

## Set-up

1. Run `Database/01_smart_tables.sql` in the EHR schema.
2. Fill `appsettings.json` (or your encrypted key-value settings file):
   - `ConnectionStrings:EhrOracle`
   - `Smart:FhirBaseUrl` = the provider FHIR API base URL (exactly), `Smart:Issuer` = `https://{ehr}/smart`
   - `Smart:SigningKeyPemFile` = an RSA 2048+ private key in PEM, e.g. `openssl genpkey -algorithm RSA -pkeyopt rsa_keygen_bits:2048 -out ehr-smart.pem`
   - `Idp:*` = the EHR application's registration at your IdP. Register the redirect URI
     `https://{ehr}/smart/idp-signin` (the OpenID Connect middleware handles it, then forwards to S2 `/smart/idp-callback`).
   - `Idp:PractitionerIdClaim`, or replace `ClaimPractitionerLookup` with a lookup in your user table.
3. Insert one `PA_SMART_CLIENT` row per payer app (see the Tables Guide).
4. Send the provider team the URLs of S1, S3, S4 and the issuer; they go into the FHIR API `SmartConfiguration` settings.

## Demo mode: local JSON files instead of Oracle

While the client's Oracle tables are not ready, the API can keep the three tables as local files, so the React demo
app (`PriorAuthDemoApp`) can call A1 and the payer DTR app can call S1-S4.

- `appsettings.json` -> `"Storage": { "Provider": "LocalFile", "LocalFileFolder": "LocalData" }`
  (`"Oracle"` = the database, as before; nothing else changes).
- One file per table, JSON names = column names: `LocalData/PA_SMART_CLIENT.json` (payer apps, edit by hand),
  `LocalData/PA_SMART_LAUNCH.json` (A1 writes), `LocalData/PA_SMART_AUTH_CODE.json` (S2 writes, S3 removes).
- `Cors:DemoAppOrigins` = the demo app's origin (default `http://localhost:5400`), so the browser may call A1.
- Demo app Settings -> Client REST API URL = `https://{this API}/api/prior-auth-data`.
- Code: `Data/I*Repository.cs` (interfaces), `Data/LocalFile/*` (file version), `Configuration/StorageSettings.cs`.
  Everything for the demo is marked `DEMO`. Not for production: one process only, the whole file is read per call.

## Notes

- S1 keeps the checked request in the ASP.NET Core session (memory). With more than one EHR server, use a distributed
  cache (Redis, SQL Server) or sticky sessions.
- Behind a reverse proxy, add `UseForwardedHeaders` so the OpenID Connect redirect URI uses the public host and https.
- No refresh tokens are issued; the clinician opens the app again after 60 minutes.
