namespace HaparootSpace.Infrastructure
{
    // Browser-side protection: blocks inline/injected scripts (XSS), click-jacking, MIME sniffing, etc.
    public class SecurityHeadersMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly string _csp;

        public SecurityHeadersMiddleware(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            // No 'unsafe-inline' / 'unsafe-eval' for scripts: every script is a file under /js.
            // neshan.org is the map on the location page.
            _csp = string.Join("; ",
                "default-src 'self'",
                "script-src 'self' https://static.neshan.org",
                "style-src 'self' 'unsafe-inline' https://static.neshan.org",
                "img-src 'self' data: blob: https://*.neshan.org",
                "font-src 'self' data:",
                "connect-src 'self' https://*.neshan.org",
                "frame-src 'none'",
                "frame-ancestors 'none'",
                "object-src 'none'",
                "base-uri 'self'",
                "form-action 'self'",
                "manifest-src 'self'");
        }

        public Task Invoke(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                var h = context.Response.Headers;
                // Only ask the browser to upgrade sub-requests when the page itself came over HTTPS,
                // so the site still works over plain HTTP before the certificate is installed.
                h.ContentSecurityPolicy = context.Request.IsHttps ? _csp + "; upgrade-insecure-requests" : _csp;
                h.XContentTypeOptions = "nosniff";
                h.XFrameOptions = "DENY";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = "camera=(), microphone=(), payment=(), usb=(), geolocation=(self)";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h["Cross-Origin-Resource-Policy"] = "same-origin";
                if (Seo.IsPrivatePath(context.Request.Path))
                    h["X-Robots-Tag"] = "noindex, nofollow"; // panels, cart, login: never in search results
                h.Remove("Server");
                h.Remove("X-Powered-By");
                return Task.CompletedTask;
            });
            return _next(context);
        }
    }
}
