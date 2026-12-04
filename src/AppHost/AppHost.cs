var builder = DistributedApplication.CreateBuilder(args);

// SQL Server in Docker, with its files in a volume so removing the container doesn't erase them.
var sqlServer = builder.AddSqlServer("sql")
    .WithContainerName("okolariet-sql")
    .WithDataVolume();

var database = sqlServer.AddDatabase("okolariet");

var api = builder.AddDotnetProject("api", "../../Host/Host.csproj")
    .WithReference(database)
    .WaitFor(database);

builder.AddDotnetProject("web", "../Web/Web.csproj")
    .WaitFor(api);

builder.Build().Run();