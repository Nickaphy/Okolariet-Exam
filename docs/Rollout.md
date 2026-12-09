# Rollout

How the system would be put into use at Økolariet, and what is still missing before that can happen.

## The three parts

| Part | What it is | Needs |
|---|---|---|
| Database | Any SQL Server (an existing server at Økolariet, Azure SQL or similar) | A database and a user that may create tables |
| API (the Host) | An ordinary ASP.NET Core app | .NET 10 runtime, or Docker |
| Web (admin + kiosk) | Static files (Blazor WebAssembly) | Any web server that can serve files |

Økolariet does not have to run Docker. Docker Compose (database + API) is only how we run the system during development.

**Why the database can be swapped:** the system is built with Hexagonal Architecture. Domain and Application only talk
to ports (interfaces), and only the adapters in `src/Infrastructure` know the database (EF Core) and where files are
stored (a local folder). Another SQL Server only needs a new connection string. A completely different database
(e.g. PostgreSQL) means changing Infrastructure only: the EF Core provider, new migrations, the RowVersion
concurrency columns and the duplicate-key error codes that the adapters check. Domain, Application, Api and Web stay as they are.

## Running the API

All settings come from environment variables. Locally they can be in a `.env` file instead (copy `.env.example`):

| Setting | What it is |
|---|---|
| `ConnectionStrings__Okolariet` | Connection string to the database |
| `JwtSettings__Secret` | Signing key for logins, at least 32 random bytes, new for each installation |
| `SeedAdmin__Email`, `SeedAdmin__Password` | The first admin, created only while there are no staff |
| `Cors__WebOrigin` | The address the Web is served from (several separated by `;`) |
| `FileStorage__RootPath` | Folder for uploaded files (default `uploads` next to the API) |

The Host reads `.env` from its folder or a folder above it when it starts. A real environment variable always wins over
`.env`, so a server can use proper environment variables and the `.env` file is only a convenience.

On its first start the API creates the database tables (EF Core migrations), the first admin, the nickname words and an
example exhibition. On later starts it applies new migrations only, so an update keeps the data.

**Option A: Docker (API only, the database is Økolariet's own)**
```
docker build -t okolariet-api .
docker run -d --name okolariet-api -p 5101:8080 --env-file .env -e FileStorage__RootPath=/app/uploads -v okolariet-uploads:/app/uploads okolariet-api
```

**Option B: without Docker**
```
dotnet publish Host -c Release -o publish/api
cd publish/api
dotnet Host.dll
```
With `.env` (or the environment variables) next to `Host.dll`. On a Windows server it would normally run under IIS or as a service.

**Aspire** (`src/AppHost`) is our development launcher, not a way to run the system at Økolariet. It starts the API and the
Web as local processes and SQL Server in a Docker container, and shows logs and traces in its dashboard.

## Running the Web

1. Set `Api:BaseUrl` in `src/Web/wwwroot/appsettings.json` to the API's address, e.g. `http://localhost:5101/api/v1`.
2. `dotnet publish src/Web -c Release -o publish/web`
3. Serve `publish/web/wwwroot` with any web server (IIS, nginx, ...). Unknown paths must return `index.html` (Blazor routing).
4. Put that address in the API's `Cors__WebOrigin`.

The kiosk is the Web's `/kiosk/<project id>` in a browser in kiosk mode (see the README). A project must be published first.

## Missing before a full rollout

- **Hosting decision:** where the API, the Web and the database run at Økolariet. Everything is set up for `localhost` today.
- **HTTPS:** the API and the Web run on plain HTTP. Outside one PC they need HTTPS (certificate, or a reverse proxy in front).
- **Production settings:** `ASPNETCORE_ENVIRONMENT=Production` (the compose file uses `Development`), real secrets stored
  as environment variables or in a secret store, and a new `JwtSettings__Secret`.
- **Database rights:** the API creates and changes tables itself. If Økolariet's IT wants to control that, generate a script
  with `dotnet ef migrations script --idempotent --project src/Infrastructure --startup-project Host` and let them run it,
  so the API can use a user with read/write rights only.
- **File storage:** uploads are saved in a local folder. It is recommended to be a folder that is backed up, or a new adapter for e.g. blob storage.
- **Backup:** the database through Økolariet's normal backup, plus the uploads folder.
- **Monitoring:** logs only go to the console; there is no health check endpoint.
- **Abuse protection:** only login is rate limited. The anonymous kiosk endpoints (sessions, answers, scores) are not.
- **Features left out (MoSCoW "would have"):** password reset, and staff roles other than Admin.

