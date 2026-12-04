# Okolariet

## Starting the project
1. Start Docker Desktop (it can stay running in the background).
2. Copy `.env.example` to `.env` and fill it in (JWT secret, SQL password, the connection string and the first admin).
   `MSSQL_SA_PASSWORD` and the password in `ConnectionStrings__Okolariet` must be the same.
3. In Visual Studio, set **both Web and Host** as startup projects (Solution -> Configure Startup Projects -> Multiple startup projects)
   and press F5.
   - The Web is the UI (WASM) on http://localhost:5132.
   - The Host is the server: it builds the API, Application and Infrastructure together, and listens on http://localhost:5101.
   - Building the Host in Debug starts the SQL Server container by itself (`docker compose up -d --wait sql`, see `Host/Host.csproj`).
     You do not start it by hand. If Docker is not running you get a build warning and the Host cannot reach the database.
     Skip the step with `-p:SkipSqlStart=true`.

The database is created on the first start. SQL Server only reads its password the first time a volume is created:
if you change `MSSQL_SA_PASSWORD` or the database layout later, reset it with `docker compose down -v` (this deletes the local data).
Use `docker compose stop` to stop the database without deleting it.

### Running the server in Docker instead
`docker compose --profile docker up --build -d` runs the same Host as a container, on the same address (http://localhost:5101),
so the Web needs no change. Only one of the two can run at a time. Rebuild with `--build` after every backend change:
the container holds a copy of the code, and uploaded files live in the container's own `uploads` volume.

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
