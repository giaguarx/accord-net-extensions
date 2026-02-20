using Knonet.Components;
using Knonet.Services;

var builder = WebApplication.CreateBuilder(args);

// Servizi Blazor Server
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Servizi Knonet (scoped per sessione utente)
builder.Services.AddScoped<KnonetService>();
builder.Services.AddScoped<NavigationService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
}

app.UseStaticFiles();
app.UseAntiforgery();

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
