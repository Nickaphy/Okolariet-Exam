using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace IntegrationTests;

// Every test class in this collection shares one API and one database, and the classes run one after another.
// Each test creates its own projects, so the tests don't depend on each other.
[CollectionDefinition(Name)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "API";
}

// Starts the real API (Host = Api + Application + Infrastructure, the same DI as in Docker) in memory, against a real
// SQL Server in a throwaway Docker container. The database is built by the EF Core migrations and seeded like on a first
// start, so these tests also prove that the migrations, the seeding and the DI wiring work.
// Needs Docker running (Docker Desktop locally; the GitHub runner has it).
public sealed class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "seed.owner@example.com";
    public const string AdminPassword = "Kiosk#Otter2026xyz";

    private readonly MsSqlContainer sql = new MsSqlBuilder()
        .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
        .Build();

    private readonly string uploads = Path.Combine(Path.GetTempPath(), "okolariet-it-" + Guid.NewGuid().ToString("N"));

    // Logged in as the seeded admin.
    public HttpClient Admin { get; private set; } = null!;

    // Not logged in, like the kiosk.
    public HttpClient Anonymous() => CreateClient();

    public async Task InitializeAsync()
    {
        await sql.StartAsync();

        // Environment variables, because Program reads its settings while it starts (and they win over a developer's .env).
        var connectionString = new SqlConnectionStringBuilder(sql.GetConnectionString()) { InitialCatalog = "okolariet_it" }.ConnectionString;
        Environment.SetEnvironmentVariable("ConnectionStrings__Okolariet", connectionString);
        Environment.SetEnvironmentVariable("JwtSettings__Secret", "integration-test-secret-that-is-longer-than-32-bytes!");
        Environment.SetEnvironmentVariable("SeedAdmin__Email", AdminEmail);
        Environment.SetEnvironmentVariable("SeedAdmin__Password", AdminPassword);
        Environment.SetEnvironmentVariable("FileStorage__RootPath", uploads);

        Admin = CreateClient();   // the first client starts the API: migrations and seeding run here
        var token = await Api.LoginAsync(Anonymous(), AdminEmail, AdminPassword);
        Admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Development");

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await sql.DisposeAsync();
        try { Directory.Delete(uploads, recursive: true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
    }
}
