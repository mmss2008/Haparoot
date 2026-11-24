using HaparootSpaceCore.Tools;
using HaparootSpaceMenu;
using HaparootSpaceMenu.Components;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 64 * 1024; // the menu only reads; no uploads
});

// Same DataLayer + Core as the MVC site (shared database).
builder.Services.AddHaparootCore(builder.Configuration);
builder.Services.Configure<MenuOptions>(builder.Configuration.GetSection("Menu"));

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(o =>
    {
        o.DetailedErrors = builder.Environment.IsDevelopment();
        o.DisconnectedCircuitMaxRetained = 50;
    })
    .AddHubOptions(o =>
    {
        o.MaximumReceiveMessageSize = 32 * 1024; // the menu only sends tiny search/filter events
    });

builder.Services.AddHsts(o => o.MaxAge = TimeSpan.FromDays(365));

var app = builder.Build();

// On the server the menu lives under /menu (an IIS sub-application). IIS passes the
// path base automatically; this setting is for running it behind another proxy.
var pathBase = app.Configuration["Menu:PathBase"];
if (!string.IsNullOrWhiteSpace(pathBase))
    app.UsePathBase(pathBase);

app.UseMiddleware<CanonicalHostMiddleware>();   // www -> bare domain (SEO)

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);

app.UseMiddleware<MenuSecurityHeaders>();
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
