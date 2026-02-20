using Microsoft.EntityFrameworkCore;
using Scribe.Server.Data;
using Scribe.Server.Services;

var builder = WebApplication.CreateBuilder(args);

// ── Database ────────────────────────────────────────────────────────────────
var dbPath = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
    "Scribe", "scribe.db");
Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);

builder.Services.AddDbContext<ScribeDbContext>(opt =>
    opt.UseSqlite($"Data Source={dbPath}"));

// ── Application Services ────────────────────────────────────────────────────
builder.Services.AddScoped<IAgentService, AgentService>();
builder.Services.AddScoped<IOperationService, OperationService>();
builder.Services.AddScoped<IReleaseService, ReleaseService>();
builder.Services.AddScoped<IEmailService, EmailService>();

// Playwright executor: singleton so the same browser instance is shared across operations
builder.Services.AddSingleton<PlaywrightExecutorService>();

// Register the orchestrator – it receives PlaywrightExecutorService via ctor injection
builder.Services.AddHostedService<AgentOrchestratorService>();

// ── ASP.NET Core ────────────────────────────────────────────────────────────
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new() { Title = "Scribe API", Version = "v1" });
});

// Enable CORS for Blazor WASM development
builder.Services.AddCors(opt =>
    opt.AddDefaultPolicy(p =>
        p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// ── DB initialisation ───────────────────────────────────────────────────────
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ScribeDbContext>();
    await DbInitializer.InitializeAsync(db);
}

// ── Middleware ──────────────────────────────────────────────────────────────
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c => c.SwaggerEndpoint("/swagger/v1/swagger.json", "Scribe API v1"));
    app.UseWebAssemblyDebugging();
}

app.UseCors();
app.UseBlazorFrameworkFiles();
app.UseStaticFiles();
app.UseRouting();
app.MapControllers();

// Fall back to index.html for all non-API routes (SPA routing)
app.MapFallbackToFile("index.html");

app.Run();
