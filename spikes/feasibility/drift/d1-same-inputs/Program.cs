using Microsoft.EntityFrameworkCore;
using QfWorkbook.Api;
using QfWorkbook.Components;
using QfWorkbook.Data;
using QfWorkbook.Services;

var builder = WebApplication.CreateBuilder(args);

// Serve the framework and component files straight from the build output in every
// environment, so `dotnet run` works the same with or without a launch profile.
builder.WebHost.UseStaticWebAssets();

// The database lives in one SQLite file in QF_SPIKE_DATA_DIR (default ./data).
var dataDir = Environment.GetEnvironmentVariable("QF_SPIKE_DATA_DIR");
if (string.IsNullOrWhiteSpace(dataDir)) dataDir = "data";
dataDir = Path.GetFullPath(dataDir);
Directory.CreateDirectory(dataDir);
var dbPath = Path.Combine(dataDir, "workbook.db");

builder.Services.AddDbContextFactory<WorkbookDb>(o => o.UseSqlite($"Data Source={dbPath}"));
builder.Services.AddSingleton<Workbook>();
builder.Services.AddScoped<PersonState>();
builder.Services.ConfigureHttpJsonOptions(o =>
    o.SerializerOptions.Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping);

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

var app = builder.Build();

// Bring the database up to the current version (creates it if it is new).
using (var scope = app.Services.CreateScope())
{
    var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<WorkbookDb>>();
    using var db = factory.CreateDbContext();
    db.Database.Migrate();
}
app.Logger.LogInformation("Data is kept in {DbPath}", dbPath);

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
