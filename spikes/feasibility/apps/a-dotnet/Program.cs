using Microsoft.EntityFrameworkCore;
using QfSpike.Api;
using QfSpike.Components;
using QfSpike.Data;
using QfSpike.Services;

var builder = WebApplication.CreateBuilder(args);

// Database: one SQLite file in QF_SPIKE_DATA_DIR (default ./data).
var dataDir = Path.GetFullPath(Environment.GetEnvironmentVariable("QF_SPIKE_DATA_DIR") is { Length: > 0 } d ? d : "./data");
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "workbook.db");
builder.Services.AddDbContextFactory<AppDb>(o => o.UseSqlite($"Data Source={dbPath};Foreign Keys=True;Default Timeout=30"));

builder.Services.AddScoped<ActorService>();
builder.Services.AddScoped<ProcessService>();
builder.Services.AddScoped<RequirementService>();
builder.Services.AddScoped<CurrentPerson>();

builder.Services.AddRazorComponents().AddInteractiveServerComponents();

var app = builder.Build();

// Upgrades: apply any pending migrations before serving.
using (var scope = app.Services.CreateScope())
{
    await using var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDb>>().CreateDbContextAsync();
    await db.Database.MigrateAsync();
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
}
app.Logger.LogInformation("Database file: {Path}", dbPath);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapApi();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
