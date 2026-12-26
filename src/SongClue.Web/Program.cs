using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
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
var rawConnectionString = builder.Configuration.GetConnectionString("songcluedb")
    ?? throw new InvalidOperationException(
        "Connection string 'songcluedb' was not found. Run the Aspire AppHost, or set "
        + "ConnectionStrings__songcluedb to point at a PostgreSQL server.");
var connectionString = PostgresConnectionString.Normalize(rawConnectionString);

// Azure Container Apps terminates TLS at the ingress edge and forwards plain HTTP internally.
// Trusting those forwarded headers ensures redirects and Secure auth cookies work properly.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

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
builder.Services.AddSingleton<VenueTime>();
builder.Services.AddSingleton<HostAuthOptions>();
builder.Services.AddSingleton<IAuthorizationHandler, HostAuthorizationHandler>();

builder.Services.AddAuthentication(HostAuth.Scheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.AccessDeniedPath = "/login";
        options.Cookie.Name = "songclue.host";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromDays(30);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
    options.AddPolicy(HostAuth.PolicyName, policy => policy.AddRequirements(new HostRequirement())));

builder.Services.AddCascadingAuthenticationState();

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

app.UseForwardedHeaders();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/auth/login", async (
    HttpContext httpContext,
    HostAuthOptions authOptions,
    [FromForm] string? passcode,
    [FromForm] string? returnUrl) =>
{
    var safeReturnUrl = HostAuth.SanitizeReturnUrl(returnUrl);

    if (authOptions.IsOpenForDevelopment)
    {
        return Results.LocalRedirect(safeReturnUrl);
    }

    if (!authOptions.VerifyPasscode(passcode))
    {
        var encoded = Uri.EscapeDataString(safeReturnUrl);
        return Results.LocalRedirect($"/login?error=1&returnUrl={encoded}");
    }

    await httpContext.SignInAsync(
        HostAuth.Scheme,
        HostAuth.CreatePrincipal(),
        new AuthenticationProperties { IsPersistent = true });

    return Results.LocalRedirect(safeReturnUrl);
}).DisableAntiforgery().AllowAnonymous();

app.MapPost("/auth/logout", async (HttpContext httpContext) =>
{
    await httpContext.SignOutAsync(HostAuth.Scheme);
    return Results.LocalRedirect("/login");
}).DisableAntiforgery().AllowAnonymous();

app.MapStaticAssets();
app.MapDefaultEndpoints();

// Lightweight zero-DB probe for container platform health checks (MapDefaultEndpoints only
// registers /alive in Development). Keeps Neon asleep when the app is idle.
if (!app.Environment.IsDevelopment())
{
    app.MapGet("/alive", () => Results.Ok("ok")).AllowAnonymous();
}

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
