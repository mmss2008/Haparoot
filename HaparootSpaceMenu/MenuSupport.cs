namespace HaparootSpaceMenu
{
    public class MenuOptions
    {
        // Address of the main (MVC) site, for the "back to Haparoot" links.
        public string MainSiteUrl { get; set; } = "/";
        public string PathBase { get; set; } = "";
    }

    // Same browser protections as the main site. Blazor Server needs 'self' websockets and
    // inline styles; it does not need inline scripts or eval.
    public class MenuSecurityHeaders
    {
        private readonly RequestDelegate _next;
        private readonly string _csp;

        public MenuSecurityHeaders(RequestDelegate next, IWebHostEnvironment env)
        {
            _next = next;
            _csp = string.Join("; ",
                "default-src 'self'",
                "script-src 'self'",
                "style-src 'self' 'unsafe-inline'",
                "img-src 'self' data:",
                "font-src 'self' data:",
                "connect-src 'self' ws: wss:",
                "frame-ancestors 'none'",
                "object-src 'none'",
                "base-uri 'self'",
                "form-action 'self'");
        }

        public Task Invoke(HttpContext context)
        {
            context.Response.OnStarting(() =>
            {
                var h = context.Response.Headers;
                h.ContentSecurityPolicy = context.Request.IsHttps ? _csp + "; upgrade-insecure-requests" : _csp;
                h.XContentTypeOptions = "nosniff";
                h.XFrameOptions = "DENY";
                h["Referrer-Policy"] = "strict-origin-when-cross-origin";
                h["Permissions-Policy"] = "camera=(), microphone=(), payment=(), geolocation=()";
                h["Cross-Origin-Opener-Policy"] = "same-origin";
                h.Remove("Server");
                h.Remove("X-Powered-By");
                return Task.CompletedTask;
            });
            return _next(context);
        }
    }
}
