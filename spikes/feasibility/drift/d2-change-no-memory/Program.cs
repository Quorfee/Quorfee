using Microsoft.EntityFrameworkCore;
using Workbook.Api;
using Workbook.Components;
using Workbook.Data;
using Workbook.Services;

var builder = WebApplication.CreateBuilder(args);

// Data folder: QF_SPIKE_DATA_DIR, defaulting to ./data (relative to the folder the app is started from).
var dataDir = Environment.GetEnvironmentVariable("QF_SPIKE_DATA_DIR");
if (string.IsNullOrWhiteSpace(dataDir)) dataDir = "data";
dataDir = Path.GetFullPath(dataDir);
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "workbook.db");

builder.Services.AddDbContextFactory<WorkbookDb>(o => o.UseSqlite($"Data Source={dbPath}"));
builder.Services.AddSingleton<WorkbookService>();
builder.Services.AddScoped<UserState>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Skip);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Upgrades: apply any pending EF Core migrations on start, so existing data is carried forward.
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<WorkbookDb>>();
    using var db = factory.CreateDbContext();
    db.Database.Migrate();
    db.Database.ExecuteSqlRaw("PRAGMA journal_mode=WAL;");
}
app.Logger.LogInformation("Database file: {DbPath}", dbPath);

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseAntiforgery();

app.MapStaticAssets();
app.MapWorkbookApi();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
