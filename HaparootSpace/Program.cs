using HaparootSpace.Infrastructure;
using HaparootSpaceCore.Tools;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.FileProviders;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

#region Request limits (oversized / "bomb" requests are cut off before they reach MVC)
builder.WebHost.ConfigureKestrel(k =>
{
    k.AddServerHeader = false;
    k.Limits.MaxRequestBodySize = 4 * 1024 * 1024;
    k.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    k.Limits.MaxRequestLineSize = 8 * 1024;
});
builder.Services.Configure<IISServerOptions>(o => o.MaxRequestBodySize = 4 * 1024 * 1024);
builder.Services.Configure<FormOptions>(o =>
{
    o.MultipartBodyLengthLimit = ImageUploadService.MaxBytes + 512 * 1024;
    o.ValueCountLimit = 100;
    o.ValueLengthLimit = 16 * 1024;
    o.KeyLengthLimit = 256;
});
#endregion

#region Services
builder.Services.AddHaparootCore(config);
builder.Services.Configure<SiteOptions>(config.GetSection("Site"));
builder.Services.Configure<SeoOptions>(config.GetSection("Seo"));

// Razor still HTML-encodes < > & " ' everywhere (XSS protection), but leaves Persian letters as-is
// instead of turning every character into &#x...; (pages were several times bigger, which hurts SEO/speed).
builder.Services.Configure<Microsoft.Extensions.WebEncoders.WebEncoderOptions>(o =>
    o.TextEncoderSettings = new System.Text.Encodings.Web.TextEncoderSettings(System.Text.Unicode.UnicodeRanges.All));
builder.Services.AddScoped<ImageUploadService>();
builder.Services.AddHttpContextAccessor();

builder.Services.AddControllersWithViews(o =>
{
    // Every POST/PUT/DELETE needs a valid anti-forgery token (CSRF protection).
    o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
});

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "haparoot.af";
    o.Cookie.HttpOnly = true;
    o.Cookie.SameSite = SameSiteMode.Strict;
    o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
    o.HeaderName = "X-CSRF-TOKEN";
});

// Login cookies stay valid across app-pool restarts and deployments.
var keysPath = config["DataProtection:KeysPath"];
if (string.IsNullOrWhiteSpace(keysPath))
    keysPath = Path.Combine(builder.Environment.ContentRootPath, "App_Data", "keys");
var dataProtection = builder.Services.AddDataProtection()
    .SetApplicationName("HaparootSpace")
    .PersistKeysToFileSystem(new DirectoryInfo(keysPath));
// Machine-level DPAPI: works on shared hosting (Plesk) where the app pool has no loaded user profile.
// The key folder itself is only readable by this site's account.
if (OperatingSystem.IsWindows())
    dataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o =>
    {
        o.Cookie.Name = "haparoot.auth";
        o.Cookie.HttpOnly = true;
        o.Cookie.SameSite = SameSiteMode.Lax;
        // Secure flag whenever the request is HTTPS (always, once the certificate is installed:
        // HTTPS redirection + HSTS are on in Production). Over plain HTTP, login still works for the first setup.
        o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        o.LoginPath = "/login";
        o.LogoutPath = "/logout";
        o.AccessDeniedPath = "/denied";
        o.SlidingExpiration = true;
        o.ExpireTimeSpan = TimeSpan.FromDays(14);
        // Kicks out users whose role/password changed or who were disabled.
        o.Events.OnValidatePrincipal = AuthCookieValidator.ValidateAsync;
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Staff, p => p.RequireRole(Roles.Admin, Roles.SuperAdmin))
    .AddPolicy(Policies.SuperAdmin, p => p.RequireRole(Roles.SuperAdmin));

builder.Services.AddHaparootRateLimiting();

if (config.GetValue("Proxy:TrustForwardedHeaders", false))
{
    // Only when the site sits behind a CDN / reverse proxy (e.g. ArvanCloud); otherwise IPs could be spoofed.
    builder.Services.Configure<ForwardedHeadersOptions>(o =>
    {
        o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
        o.ForwardLimit = 1;
    });
}

builder.Services.AddHsts(o =>
{
    o.MaxAge = TimeSpan.FromDays(365);
    o.IncludeSubDomains = false;
});
#endregion

var app = builder.Build();

Directory.CreateDirectory(Path.Combine(app.Environment.ContentRootPath, "App_Data"));
await DbSeeder.InitializeAsync(app.Services, seed: config.GetValue("Seed:Enabled", true));

#region Pipeline
if (config.GetValue("Proxy:TrustForwardedHeaders", false))
    app.UseForwardedHeaders();

app.UseMiddleware<CanonicalHostMiddleware>();   // www -> bare domain (SEO)

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/error");
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/status/{0}");

app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseHttpsRedirection();

// Product photos uploaded by admins live outside wwwroot and are served as plain files only.
var uploads = ImageUploadService.ResolveRoot(app.Environment, config);
Directory.CreateDirectory(uploads);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploads),
    RequestPath = ImageUploadService.PublicPrefix,
    ServeUnknownFileTypes = false,
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "public,max-age=604800"
});
// Serve files from wwwroot, including files added after publishing.
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapSeoEndpoints();   // /robots.txt, /sitemap.xml
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();
#endregion

app.Run();
