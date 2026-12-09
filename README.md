# Okolariet

The exhibition system for Økolariet: staff build exhibitions (pages, quizzes, media) in an admin editor, publish them as
versions, and guests play the published version on a touchscreen kiosk.

- **Web** (`src/Web`): Blazor WebAssembly UI, Danish. Admin editor and kiosk.
- **Host** (`Host/`): the backend's composition root. It wires `src/Api`, `src/Application`, `src/Domain` and
  `src/Infrastructure` together (hexagonal architecture: ports in Application, adapters in Infrastructure).
- **Contract** (`contracts/openapi.yaml`): the API is written contract-first; the Web client is generated from it with Refitter.
- **Database**: SQL Server, managed with EF Core migrations (`src/Infrastructure/Migrations`).
- How the system would be rolled out at Økolariet, and what is missing for that, is in [docs/Rollout.md](docs/Rollout.md).

## Starting the project
1. Start Docker Desktop (it can stay running in the background).
2. Copy `.env.example` to `.env` and fill it in (JWT secret, SQL password and the first admin).
   Docker Compose reads the file. The connection string for the container is built from `MSSQL_SA_PASSWORD`.
3. In the repository folder, start the database and the server:
   ```
   docker compose up --build -d
   ```
   This runs two containers: `sql` (SQL Server, also on localhost:14330 for database tools) and `api`
   (the Host: Api, Application and Infrastructure with all the dependency injection, on http://localhost:5101).
4. In Visual Studio, set **Web** as the startup project and press F5. The Web is the UI (WASM) on http://localhost:5132.

The containers keep running until you stop them, also across restarts of Docker Desktop. Day to day:
- After a change in the backend, run `docker compose up --build -d` again. The container holds a copy of the code.
- `docker compose stop` stops the containers and keeps the data. `docker compose logs api` shows the server's log.
- The database is created on the first start, and the API applies new EF Core migrations every time it starts, so a
  changed database layout no longer needs a reset. SQL Server only reads its password the first time a volume is created:
  if you change `MSSQL_SA_PASSWORD`, reset it with `docker compose down -v` (this deletes the local data and the uploaded files).

### Debugging the backend in Visual Studio
Run `docker compose stop api`, then start the **Host** project from Visual Studio (profile `http`). It listens on the same
address (http://localhost:5101), so the Web needs no change. It needs the `sql` container and a `.env` that also has
`ConnectionStrings__Okolariet` (see `.env.example`). Start `api` again with `docker compose up -d` when you are done.

## Database migrations
The database layout comes from the EF Core model in `src/Infrastructure/Database`. After changing an entity or a
configuration, add a migration (the Host is the startup project, the migrations live in Infrastructure):
- Visual Studio, Package Manager Console (Default project: **Infrastructure**, startup project: **Host**):
  `Add-Migration <Name>`
- Or a terminal in the repository folder:
  `dotnet ef migrations add <Name> --project src/Infrastructure --startup-project Host`

The API applies pending migrations itself when it starts (`docker compose up --build -d`), so there is no separate update step.

## Tests
- `tests/xUnitTests` and `tests/MoqTests`: unit tests of the domain, the use cases (with fakes and with Moq) and some adapters.
- `tests/IntegrationTests`: 50 tests that start the whole API in memory against a real SQL Server in a throwaway Docker
  container (Testcontainers), so they cover HTTP, authorization, ETags, migrations and the database. Docker Desktop must be running.
- Run everything with `dotnet test okolariet-exam.sln` or from the Test Explorer. The CI workflow (`.github/workflows/ci.yml`)
  builds, runs all tests and builds the API image on every push and pull request to `Dev`.
- Manual checks: `Host/Testing/auth.http` (log in, refresh, log out), and the API was also tried by hand in Postman.

## Update refitter file after openapi.yaml changes (Run PRISM See step 3, 4 and 5)
Note that to run a fresh refitter so that the files are updated after new changes are made to the openapi.yaml file, do the following:
1. Deleting the old file is not necessary, and can break the system (until a new one is generated)
2. Restart the PRISM container, first stop the old Docker Container by doing this (NOTE: Closing the Console will often cause PRISM to trash the container):
- docker ps
- docker stop <container id or name from the list> 
3. Now go to the filepath for the project and open a CMD: ...\source\repos\Okolariet-Exam.
4. Run this: 
- docker run --rm -v "%cd%\contracts":/tmp -p 4010:4010 stoplight/prism:5 mock -h 0.0.0.0 --multiprocess=false /tmp/openapi.yaml
5. Make sure not to close the window!!!! PRISM closes it's container by default if you do so
 - Note: Aspire and the lack of backend means you can't just run the program and use PRISM. You need to ONLY run .Web. Do this in a CMD
            - dotnet run --project src/Web --launch-profile http
            - Go to http://localhost:5132
6. Open a new CMD on the Okolariet-Exam, likely: ....\repos\Okolariet-Exam
7. Run this in in the CMD (Only necessary once per session): 
- dotnet tool restore 
8. Run the following:
- dotnet refitter --settings-file src\web\.refitter

## Running the kiosk on the touchscreen

The kiosk page blocks right-click, long-press, dragging, text selection and the usual developer-tools
shortcuts itself (wwwroot/js/oekolariet.js, `lockKiosk`). A web page can't block everything, so on the
real touchscreen also lock the browser:

1. Start the browser straight on the kiosk address in kiosk mode (not via Start in the admin, which opens a normal pop-up window):
- "C:\Program Files\Google\Chrome\Application\chrome.exe" --kiosk --app=http://localhost:5132/kiosk/<project id> --user-data-dir=C:\kiosk-profile
- Edge works the same way: msedge.exe --kiosk http://localhost:5132/kiosk/<project id> --edge-kiosk-type=fullscreen
2. Turn the developer tools off with the browser policy DeveloperToolsAvailability = 2 (Windows registry):
- Chrome: HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Google\Chrome  DeveloperToolsAvailability (DWORD) = 2
- Edge:   HKEY_LOCAL_MACHINE\SOFTWARE\Policies\Microsoft\Edge   DeveloperToolsAvailability (DWORD) = 2
- Check it on chrome://policy (or edge://policy). F12 and right-click → Inspect then do nothing.
