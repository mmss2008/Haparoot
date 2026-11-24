using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;

namespace HaparootSpaceCore.Tools
{
    // SEO: www.alamehaparoot.ir -> alamehaparoot.ir (301), so search engines see one copy of each page.
    // Only the www. variant of the configured host is redirected (no open redirect via Host header).
    // Shared by the MVC site and the Blazor menu. Setting: Seo:CanonicalHost (empty = off).
    public sealed class CanonicalHostMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string? _host;

        public CanonicalHostMiddleware(RequestDelegate next, IConfiguration config)
        {
            _next = next;
            var host = config["Seo:CanonicalHost"];
            _host = string.IsNullOrWhiteSpace(host) ? null : host.Trim().ToLowerInvariant();
        }

        public Task Invoke(HttpContext context)
        {
            if (_host is not null &&
                string.Equals(context.Request.Host.Host, "www." + _host, StringComparison.OrdinalIgnoreCase))
            {
                var request = context.Request;
                var target = $"https://{_host}{request.PathBase.ToUriComponent()}{request.Path.ToUriComponent()}{request.QueryString.ToUriComponent()}";
                context.Response.StatusCode = StatusCodes.Status301MovedPermanently;
                context.Response.Headers.Location = target;
                return Task.CompletedTask;
            }
            return _next(context);
        }
    }
}
