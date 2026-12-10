# GritTrack API

The back end for GritTrack. It stores courses in **a JSON file or SQL Server** (you pick), and
every create, update and delete needs a **login token** (you can turn that off for a demo).
The MAUI app only ever talks to this API over HTTP. It never touches SQL Server.

## Endpoints

The endpoint table (method, URL, login, status codes) is in the [root README](../README.md#api-endpoints).

### What a course has to look like

These are checked on POST and PUT. Break one and you get a 400 with the message.

| Field | Rule |
| --- | --- |
| `name` | Required. 100 characters max. |
| `courseCode` | Required. 10 characters max. Has to be unique (spaces around it and upper/lower case don't count). |
| `instructor` | Optional. 100 characters max. |
| `credits` | 0 to 6. |
| `currentGrade` | Required. A letter grade from A to F, like `A-`, `B+` or `F`. |

`id`, `gradePoints` and `createdAt` are set by the server. If you send them they're ignored.

## Settings that matter

All in `appsettings.json` unless noted.

| Setting | Values | What it does |
| --- | --- | --- |
| `DataSource` | `Json` or `SqlServer` | Where courses live. Picked once at startup. |
| `Auth:Enabled` | `true` or `false` (ships as `false`) | `true`: writes need a token. `false`: anyone can write and `/api/auth/login` answers 404. It ships `false` so a fresh clone starts with no setup. Turn it on with `Auth__Enabled=true` after step 4. |
| `Auth:DemoUserName` | text (default `demo`) | The one demo account. Not a secret. |
| `Auth:SigningKey` | long random text | **Secret.** Signs the tokens. User Secrets only. |
| `Auth:DemoPassword` | text | **Secret.** The demo account's password. User Secrets only. |
| `MSSQL_SA_PASSWORD` | text | **Secret.** The SQL Server password. `.env` file (or User Secrets). |

You can override any setting for one run with an environment variable, for example
`DataSource=SqlServer` or `Auth__Enabled=false`, without editing a file.

**No secrets are ever committed.** `.env`, `Data/*.json` and `Data/*.tmp` are gitignored.
The signing key and demo password live in `dotnet user-secrets` on your machine only.
If `Auth:Enabled` is `true` and a secret is missing, the app refuses to start and tells you which one. With the shipped default (`false`) no secret is needed to start.

## From a fresh clone to a running app

### 1. What you need

- .NET 10 SDK
- A container engine that understands `docker compose` (Docker Desktop, or Podman with the docker CLI)
- Node.js, only if you want to run the Postman collection from the command line (newman)
- For the MAUI app: the .NET MAUI workloads (see the root README)

### 2. The SQL Server password (`.env`)

From the repo root (the folder with `compose.yaml`):

```bash
cp .env.example .env
```

Open `.env` and replace the placeholder with your own password: 8 or more characters with upper case,
lower case and a number. Stick to letters and numbers so it is safe inside a connection string.
`.env` is gitignored.

`.env.example` also lists the optional overrides the API reads (`DataSource`, `Database__Server`, `Database__Name`,
`Auth__Enabled`), all commented out. Leave them alone unless you want something other than the defaults in
`appsettings.json`. If you change `SQL_PORT`, change `Database__Server` to the same port. The signing key and demo
password never go in `.env`, they stay in User Secrets.

### 3. Start SQL Server

```bash
docker compose up -d
docker compose ps
```

Wait until the container shows **healthy** (about 30 seconds the first time). The data lives in a
named volume (`gritrack-sql-data`), so it survives restarts. To wipe it: `docker compose down -v`.

### 4. The login secrets (User Secrets), only if you want login ON

A fresh clone starts with login OFF, so you can skip this and still run everything. To try login, run these from the `GritTrack.Api` folder. Use your own values. Make the signing key long (32+ characters).

```bash
cd GritTrack.Api
dotnet user-secrets set "Auth:SigningKey" "<long random text, 32+ characters>"
dotnet user-secrets set "Auth:DemoPassword" "<the password you want for the demo user>"
```

User Secrets are only read when `ASPNETCORE_ENVIRONMENT=Development`, which the launch profile already sets.

### 5. Create the tables

Nothing to do: with `DataSource` = `SqlServer` the API applies the migration when it starts (it retries for
about 30 seconds while SQL Server wakes up). To do it by hand instead:

```bash
dotnet tool restore
dotnet tool run dotnet-ef database update --project GritTrack.Api
```

### 6. Run the API

```bash
dotnet run --project GritTrack.Api
```

The first two log lines tell you the mode. A fresh clone says:

```
Data source: Json
Auth: OFF
```

With login on (`$env:Auth__Enabled = "true"` first, after step 4) it says `Auth: ON`.

It listens on `https://localhost:5227` (and `http://localhost:5228`). The OpenAPI document is at `/openapi/v1.json`.
If your browser or newman complains about the certificate, run `dotnet dev-certs https --trust` once.

### 7. Switch the data source

Edit `"DataSource"` in `appsettings.json` (`"Json"` or `"SqlServer"`) and restart. Or for one run only:

```powershell
$env:DataSource = "SqlServer"; dotnet run --project GritTrack.Api
```

JSON mode keeps its data in `Data/courses.json` (created on first write, gitignored).

### 8. Turn login on or off

It ships off. Flip `"Auth": { "Enabled": ... }` in `appsettings.json`, or for one run: `$env:Auth__Enabled = "true"` (on) or `"false"` (off).

## Postman

Files in `postman/`:

- `GritTrack.postman_collection.json` the requests and tests
- `GritTrack-AuthOn.postman_environment.json` for runs with login on
- `GritTrack-AuthOff.postman_environment.json` for runs with login off

Import these from `GritTrack.Api/postman/`.

**In Postman:** import all three files, pick the environment that matches how the API is running, and run the
collection in the Collection Runner. For the Auth ON environment, type the demo password into the
`demoPassword` value (it ships empty on purpose). For Auth OFF you can leave it empty: "Login - correct password"
fills in a stand-in for itself, because the API still wants *some* password in the body before it answers 404.
Every request is green in both modes, with either data source.
The only things that change with the switch: login (404 when auth is off) and writes without a token
(401 when auth is on). The collection creates its own test courses and deletes them at the end.

**From the command line** (newman):

```bash
npm install -g newman
newman run postman/GritTrack.postman_collection.json -e postman/GritTrack-AuthOn.postman_environment.json --env-var "demoPassword=<your demo password>" --insecure
newman run postman/GritTrack.postman_collection.json -e postman/GritTrack-AuthOff.postman_environment.json --insecure
```

Postman's desktop app checks HTTPS certificates by default, and it doesn't trust the ASP.NET dev certificate, so every request fails with an SSL error before it even reaches the API. Either run `dotnet dev-certs https --trust` once, or turn off **Settings > General > SSL certificate verification** in Postman.

`--insecure` is only needed when your machine does not trust the ASP.NET development certificate.

The Postman files are checked by `GritTrack.Api.Tests/Postman` (valid JSON, no undefined variables, names that match the status each script checks). If you edit them, run `dotnet test GritTrack.Api.Tests` before you commit. See [docs/testing.md](../docs/testing.md).

## Where the app looks for the API

Start the API (step 6) and leave it running, then run the app (see the root README). The address lives in `GritTrack/Services/Api/ApiSettings.cs`:

| Where the app runs | Address it uses |
| --- | --- |
| Windows | `https://localhost:5227` |
| Android emulator | `https://10.0.2.2:5227` (the emulator's name for your PC) |
| A real phone | Change `ApiSettings` to your PC's network address |

Debug builds accept the ASP.NET development certificate on those addresses. This follows Microsoft Learn's
"Connect to local web services from Android emulators and iOS simulators".

## Troubleshooting

| Problem | Try this |
| --- | --- |
| `Auth:Enabled is true but Auth:SigningKey is missing...` | Do step 4, and run from a Development environment (the launch profile does that). Or leave `Auth:Enabled` on `false` (the default). |
| `DataSource is SqlServer but MSSQL_SA_PASSWORD is not set` | Do step 2. The API looks for `.env` in the current folder and every parent folder. |
| `docker compose up` says `set MSSQL_SA_PASSWORD in .env` | Do step 2 first. |
| Container never becomes healthy | `docker compose logs sql`. The password probably breaks SQL Server's rules (too short, no number). After fixing `.env`, run `docker compose down -v` and start again. |
| API logs `Database not ready yet` | Normal for a few seconds. If it never goes away, check `docker compose ps` and that nothing else is using port 1433. |
| Login works in Postman but the app says it cannot reach the server | The API is not running, or the app is on an Android emulator and `ApiSettings` points at `localhost`. |
| Certificate errors | `dotnet dev-certs https --trust`, or add `--insecure` to newman. |
| App shows "Sign in" forever on a save | You backed out of the sign in page. Save again and sign in. |
| Port 5227 is taken | Change `applicationUrl` in `Properties/launchSettings.json`, `ApiPort` in `ApiSettings.cs`, and `baseUrl` in the Postman environments. |
