using System.Net;
using System.Threading.RateLimiting;

namespace HaparootSpace.Infrastructure
{
    // Per-IP request budgets. Stops brute force on logins/codes and form flooding.
    public static class RateLimits
    {
        public const string Otp = "otp";       // sending SMS codes
        public const string Auth = "auth";     // checking codes / passwords
        public const string Forms = "forms";   // public forms (collab)
        public const string Cart = "cart";     // cart actions

        public static string ClientIp(this HttpContext context) =>
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        public static IServiceCollection AddHaparootRateLimiting(this IServiceCollection services)
        {
            services.AddRateLimiter(o =>
            {
                o.RejectionStatusCode = (int)HttpStatusCode.TooManyRequests;

                // Everything: 300 requests per minute per IP (pages + images + scripts).
                o.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
                    RateLimitPartition.GetFixedWindowLimiter(ctx.ClientIp(), _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 300,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    }));

                o.AddPolicy(Otp, ctx => Fixed(ctx, 5, TimeSpan.FromMinutes(10)));
                o.AddPolicy(Auth, ctx => Fixed(ctx, 15, TimeSpan.FromMinutes(5)));
                o.AddPolicy(Forms, ctx => Fixed(ctx, 5, TimeSpan.FromMinutes(10)));
                o.AddPolicy(Cart, ctx => Fixed(ctx, 60, TimeSpan.FromMinutes(1)));

                o.OnRejected = async (context, token) =>
                {
                    var response = context.HttpContext.Response;
                    response.ContentType = "text/html; charset=utf-8";
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
                        response.Headers.RetryAfter = ((int)retry.TotalSeconds).ToString();
                    await response.WriteAsync(
                        "<!doctype html><html lang=\"fa\" dir=\"rtl\"><meta charset=\"utf-8\"><title>یواش‌تر!</title>" +
                        "<body style=\"font-family:Tahoma,sans-serif;background:#FFF7EA;text-align:center;padding:60px\">" +
                        "<h1>یه کم یواش‌تر 🌼</h1><p>درخواست‌هات زیاد شد. چند دقیقه دیگه دوباره امتحان کن.</p>" +
                        "<a href=\"/\">برگشت به خانه</a></body></html>", token);
                };
            });
            return services;
        }

        private static RateLimitPartition<string> Fixed(HttpContext ctx, int permits, TimeSpan window) =>
            RateLimitPartition.GetFixedWindowLimiter(ctx.ClientIp(), _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = window,
                QueueLimit = 0
            });
    }
}
