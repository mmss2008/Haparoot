using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Entities;
using Microsoft.Extensions.Options;
using System.Text;
using System.Xml;

namespace HaparootSpace.Infrastructure
{
    // /robots.txt and /sitemap.xml
    public static class SeoEndpoints
    {
        public static void MapSeoEndpoints(this WebApplication app)
        {
            app.MapGet("/robots.txt", (HttpContext ctx, IOptions<SeoOptions> seo) =>
            {
                var baseUrl = Seo.BaseUrl(ctx, seo.Value);
                var sb = new StringBuilder();
                sb.AppendLine("User-agent: *");
                // robots.txt rules are prefixes: a plain "/me" would also block "/menu/", so the profile
                // page is listed exactly ("$" = end of URL) plus its sub-paths.
                foreach (var p in new[] { "/admin", "/superadmin", "/cart", "/me$", "/me/", "/login", "/staff", "/denied", "/status/", "/error" })
                    sb.AppendLine("Disallow: " + p);
                sb.AppendLine("Allow: /");
                sb.AppendLine();
                sb.AppendLine("Sitemap: " + baseUrl + "/sitemap.xml");
                ctx.Response.Headers.CacheControl = "public,max-age=86400";
                return Results.Text(sb.ToString(), "text/plain; charset=utf-8");
            });

            app.MapGet("/sitemap.xml", async (HttpContext ctx, IOptions<SeoOptions> seo, IOptions<SiteOptions> site, IProduct products) =>
            {
                var baseUrl = Seo.BaseUrl(ctx, seo.Value);
                var urls = new List<(string Loc, DateTime? LastMod, string Freq, string Priority)>
                {
                    (baseUrl + "/", null, "daily", "1.0"),
                    (Seo.Absolute(baseUrl, site.Value.MenuUrl), null, "weekly", "0.9"),
                    (baseUrl + "/bakery", null, "daily", "0.9"),
                    (baseUrl + "/accessory", null, "daily", "0.9"),
                    (baseUrl + "/location", null, "monthly", "0.7"),
                    (baseUrl + "/about", null, "monthly", "0.6")
                };

                foreach (var kind in new[] { ProductGroupType.BakeryProducts, ProductGroupType.AccessoryProducts })
                {
                    foreach (var p in await products.GetShopProducts(kind, null))
                        urls.Add((baseUrl + Seo.ProductPathEscaped(p), p.UpdatedAt ?? p.CreatedAt, "weekly", "0.8"));
                }

                var settings = new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = true, Async = true };
                await using var buffer = new MemoryStream();
                await using (var xml = XmlWriter.Create(buffer, settings))
                {
                    await xml.WriteStartDocumentAsync();
                    xml.WriteStartElement("urlset", "http://www.sitemaps.org/schemas/sitemap/0.9");
                    foreach (var (loc, lastMod, freq, priority) in urls)
                    {
                        xml.WriteStartElement("url");
                        xml.WriteElementString("loc", loc);
                        if (lastMod is DateTime d)
                            xml.WriteElementString("lastmod", DateTime.SpecifyKind(d, DateTimeKind.Utc).ToString("yyyy-MM-dd"));
                        xml.WriteElementString("changefreq", freq);
                        xml.WriteElementString("priority", priority);
                        xml.WriteEndElement();
                    }
                    xml.WriteEndElement();
                    await xml.WriteEndDocumentAsync();
                }

                ctx.Response.Headers.CacheControl = "public,max-age=3600";
                return Results.Bytes(buffer.ToArray(), "application/xml; charset=utf-8");
            });
        }
    }
}
