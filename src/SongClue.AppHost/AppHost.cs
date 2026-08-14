var builder = DistributedApplication.CreateBuilder(args);

// A data volume so the season survives `dotnet run` cycles. Without it every restart wipes
// the database, which makes testing a multi-game season impossible.
var postgres = builder.AddPostgres("postgres")
    .WithDataVolume("songclue-pgdata")
    .WithLifetime(ContainerLifetime.Persistent);

var database = postgres.AddDatabase("songcluedb");

builder.AddProject<Projects.SongClue_Web>("web")
    .WithReference(database)
    .WaitFor(database)
    .WithExternalHttpEndpoints();

builder.Build().Run();
