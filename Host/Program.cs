using Application;
using Infrastructure;
using Api;
using DotNetEnv;

// The Host is the composition root: it creates the DI container and resolves all dependencies.
// Project references would couple the layers directly, so this "dummy" project wires them together
// (Dependency Inversion Principle). It also starts the application and runs it until it stops.

// Reads .env from the repository root. NoClobber: a real environment variable (Docker, CI, the integration tests) wins over .env.
Env.NoClobber().TraversePath().Load();
var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration)
    .AddApi(builder.Configuration);

var app = builder.Build();

await app.Services.InitializeInfrastructureAsync(builder.Configuration);

// Only redirect to https outside Development: locally the Web calls the Host over http, and a redirect
// on a CORS preflight (OPTIONS) is not allowed by the browser, so every API call would fail.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

// Lets the integration tests start the API in memory (WebApplicationFactory<Program>).
public partial class Program { }