using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Workbook.Api;
using Workbook.Components;
using Workbook.Data;
using Workbook.Services;

var builder = WebApplication.CreateBuilder(args);
// Serve the framework's static files when run from source in any environment (local testing only).
builder.WebHost.UseStaticWebAssets();

// Database: one SQLite file in QF_SPIKE_DATA_DIR (default ./data).
var dataDir = Environment.GetEnvironmentVariable("QF_SPIKE_DATA_DIR");
if (string.IsNullOrWhiteSpace(dataDir)) dataDir = "data";
dataDir = Path.GetFullPath(dataDir);
Directory.CreateDirectory(dataDir);
var connectionString = new SqliteConnectionStringBuilder
{
    DataSource = Path.Combine(dataDir, "workbook.db"),
    ForeignKeys = true,
    DefaultTimeout = 30,
}.ToString();

builder.Services.AddDbContextFactory<AppDb>(o => o.UseSqlite(connectionString));
builder.Services.AddSingleton<WorkbookService>();
builder.Services.AddScoped<CurrentPerson>();
builder.Services.AddRazorComponents().AddInteractiveServerComponents();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter()));

var app = builder.Build();

// Upgrades: apply migrations before listening.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = await scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDb>>().CreateDbContextAsync();
    await db.Database.MigrateAsync();
    await db.Database.ExecuteSqlRawAsync("PRAGMA journal_mode=WAL;");
    await db.DisposeAsync();
}
app.Logger.LogInformation("Data folder: {DataDir}", dataDir);

app.UseAntiforgery();
app.MapStaticAssets();
app.MapWorkbookApi();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();

app.Run();
