using Scribe.DemoErp.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();
builder.Services.AddSingleton<DemoDataStore>();

// Session for login state
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(opt =>
{
    opt.Cookie.HttpOnly    = true;
    opt.Cookie.IsEssential = true;
    opt.IdleTimeout        = TimeSpan.FromHours(8);
});

var app = builder.Build();

app.UseStaticFiles();
app.UseRouting();
app.UseSession();
app.MapRazorPages();

// Default redirect to login if no session
app.Use(async (ctx, next) =>
{
    var path = ctx.Request.Path.Value ?? "";
    bool isLoginPage = path.StartsWith("/Login", StringComparison.OrdinalIgnoreCase);
    bool isStatic    = path.StartsWith("/_") || path.Contains(".");
    bool isLoggedIn  = ctx.Session.GetString("user") == "admin";

    if (!isLoggedIn && !isLoginPage && !isStatic)
    {
        ctx.Response.Redirect("/Login");
        return;
    }
    await next();
});

app.Run();
