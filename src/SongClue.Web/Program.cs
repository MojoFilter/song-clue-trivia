using Microsoft.EntityFrameworkCore;
using SongClue.Core.Data;
using SongClue.Web.Components;
using SongClue.Web.Infrastructure;
using SongClue.Web.Services;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults();

// Aspire injects this as ConnectionStrings__songcluedb. Reading it from plain configuration
// rather than an Aspire-specific component is deliberate: the same code path runs when the app
// is started standalone with the connection string in appsettings or an environment variable,
// which keeps a local-only deployment possible if venue connectivity ever proves hostile.
var connectionString = builder.Configuration.GetConnectionString("songcluedb")
    ?? throw new InvalidOperationException(
        "Connection string 'songcluedb' was not found. Run the Aspire AppHost, or set "
        + "ConnectionStrings__songcluedb to point at a PostgreSQL server.");

// A factory rather than a scoped DbContext. Blazor Server circuits are long-lived and can
// render concurrently, so a per-circuit context would be both a leak and a threading hazard.
// Short-lived contexts per operation also match the rule that every host action is its own
// immediately-persisted write.
builder.Services.AddDbContextFactory<SongClueDbContext>(options =>
    options.UseNpgsql(connectionString, npgsql =>
    {
        // Venue wifi drops. A transient failure should retry rather than surface as a failed
        // tap. Note: code that opens its own transaction must run inside the execution
        // strategy (context.Database.CreateExecutionStrategy()) or EF will throw.
        npgsql.EnableRetryOnFailure(maxRetryCount: 4, TimeSpan.FromSeconds(3), null);
    }));

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

// Singleton: the broadcaster is the one piece of shared in-memory state, fanning host actions
// out to every screen watching a game.
builder.Services.AddSingleton<GameBroadcaster>();

builder.Services.AddScoped<GameSessionService>();
builder.Services.AddScoped<RegistrationService>();
builder.Services.AddScoped<ScoringService>();
builder.Services.AddScoped<DemoGameService>();
builder.Services.AddScoped<SeasonService>();
builder.Services.AddScoped<AuthoringService>();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        // Hold a dropped circuit long enough to survive a phone locking, a walk out of range,
        // or a venue router hiccup. Reconnecting into the same circuit is invisible to the
        // host; being forced into a fresh one mid-scoring is not.
        options.DisconnectedCircuitRetentionPeriod = TimeSpan.FromMinutes(5);
        options.DisconnectedCircuitMaxRetained = 200;

        options.DetailedErrors = builder.Environment.IsDevelopment();
    });

var app = builder.Build();

await app.ApplyMigrationsAsync();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapDefaultEndpoints();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
