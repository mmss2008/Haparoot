using HaparootSpace.Models;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace HaparootSpace.Infrastructure
{
    // "Seo" section of appsettings.
    public class SeoOptions
    {
        // Public address used in canonical links, the sitemap and structured data, e.g. https://alamehaparoot.ir
        // Empty = taken from the current request (local development).
        public string BaseUrl { get; set; } = "";
        // www.<CanonicalHost> is redirected (301) to <CanonicalHost>. Empty = no redirect.
        public string CanonicalHost { get; set; } = "";
        public string City { get; set; } = "تهران";
        // e.g. "Mo-Su 08:00-23:00" (set in appsettings; a default here would be duplicated by the config binder)
        public string[] OpeningHours { get; set; } = Array.Empty<string>();
        public string PriceRange { get; set; } = "$$";
        public string GoogleSiteVerification { get; set; } = "";
        public string BingSiteVerification { get; set; } = "";
    }

    public static class Seo
    {
        public const string DefaultTitle = "کافه هپروت | کافه، خوردنی فروشی و خنزر پنزر فروشی در تهران";
        public const string DefaultDescription =
            "کافه هپروت؛ قهوه‌ی تازه، چای بار، کیک و دسر خانگی و خنزر پنزر فروشی در تهران. منوی کافه، خرید آنلاین و آدرس. با یه گل برو هپروت!";

        // Paths that must never show up in search results.
        private static readonly string[] PrivatePrefixes =
            { "/admin", "/superadmin", "/cart", "/me", "/login", "/staff", "/denied", "/status", "/error", "/logout" };

        public static bool IsPrivatePath(PathString path) =>
            PrivatePrefixes.Any(p => path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase));

        public static string BaseUrl(HttpContext context, SeoOptions options) =>
            !string.IsNullOrWhiteSpace(options.BaseUrl)
                ? options.BaseUrl.TrimEnd('/')
                : $"{context.Request.Scheme}://{context.Request.Host}{context.Request.PathBase}".TrimEnd('/');

        public static string Absolute(string baseUrl, string pathOrUrl) =>
            pathOrUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase) ? pathOrUrl : baseUrl + (pathOrUrl.StartsWith('/') ? "" : "/") + pathOrUrl;

        // Product URL with a readable Persian slug: /product/12/کیک-خامه-شکلاتی
        public static string ProductPath(Product p) => $"/product/{p.Id}/{PersianText.Slug(p.Name)}";

        // Same, percent-encoded for canonical links, the sitemap and redirects.
        public static string ProductPathEscaped(Product p) => $"/product/{p.Id}/{Uri.EscapeDataString(PersianText.Slug(p.Name))}";

        #region JSON-LD
        // Escapes < > & ' " (safe inside <script>) but keeps Persian readable.
        private static readonly JsonSerializerOptions JsonLdOptions = new()
        {
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        public static string ToJsonLd(object data) => JsonSerializer.Serialize(Prune(data), JsonLdOptions);

        // Drops empty values (dictionary entries are not covered by JsonIgnoreCondition).
        private static object? Prune(object? value) => value switch
        {
            Dictionary<string, object?> dict => dict
                .Where(kv => kv.Value is not null)
                .ToDictionary(kv => kv.Key, kv => Prune(kv.Value)),
            object?[] items => items.Select(Prune).ToArray(),
            _ => value
        };

        // Toman -> Rial (the ISO currency) for structured data.
        private static string Rial(decimal toman) => (decimal.Round(toman, 0) * 10).ToString(CultureInfo.InvariantCulture);

        public static object Cafe(string baseUrl, SiteOptions site, SeoOptions seo)
        {
            var sameAs = new[] { site.Instagram, site.Telegram }.Where(s => !string.IsNullOrWhiteSpace(s)).ToArray();
            return new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "CafeOrCoffeeShop",
                ["@id"] = baseUrl + "/#cafe",
                ["name"] = "کافه هپروت",
                ["alternateName"] = "Haparoot",
                ["slogan"] = "با یه گل برو هپروت!",
                ["description"] = DefaultDescription,
                ["url"] = baseUrl + "/",
                ["logo"] = baseUrl + "/img/logotype.png",
                ["image"] = baseUrl + "/img/og-banner.jpg",
                ["telephone"] = string.IsNullOrWhiteSpace(site.Phone) ? null : PersianText.NormalizePhone(site.Phone),
                ["address"] = new Dictionary<string, object?>
                {
                    ["@type"] = "PostalAddress",
                    ["streetAddress"] = site.Address,
                    ["addressLocality"] = seo.City,
                    ["addressCountry"] = "IR"
                },
                ["geo"] = new Dictionary<string, object?>
                {
                    ["@type"] = "GeoCoordinates",
                    ["latitude"] = site.Latitude,
                    ["longitude"] = site.Longitude
                },
                ["hasMap"] = $"https://neshan.org/maps/@{site.Latitude.ToString(CultureInfo.InvariantCulture)},{site.Longitude.ToString(CultureInfo.InvariantCulture)},{site.MapZoom}z",
                ["openingHours"] = seo.OpeningHours.Length > 0 ? seo.OpeningHours : null,
                ["hasMenu"] = Absolute(baseUrl, site.MenuUrl),
                ["servesCuisine"] = new[] { "قهوه", "کیک و دسر", "صبحانه" },
                ["priceRange"] = seo.PriceRange,
                ["sameAs"] = sameAs.Length > 0 ? sameAs : null
            };
        }

        public static object WebSite(string baseUrl) => new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "WebSite",
            ["name"] = "کافه هپروت",
            ["alternateName"] = "Haparoot",
            ["url"] = baseUrl + "/",
            ["inLanguage"] = "fa-IR"
        };

        public static object Product(string baseUrl, Product p)
        {
            var image = string.IsNullOrEmpty(p.ImageUrl) ? UiText.FallbackImage(p.ProductGroupId) : p.ImageUrl;
            return new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "Product",
                ["name"] = p.Name,
                ["description"] = string.IsNullOrWhiteSpace(p.Description) ? $"{p.Name} از {UiText.GroupName(p.ProductGroupId)} هپروت" : p.Description,
                ["image"] = new[] { Absolute(baseUrl, image) },
                ["sku"] = string.IsNullOrWhiteSpace(p.Sku) ? $"HP-{p.Id}" : p.Sku,
                ["category"] = UiText.GroupName(p.ProductGroupId),
                ["brand"] = new Dictionary<string, object?> { ["@type"] = "Brand", ["name"] = "هپروت" },
                ["offers"] = new Dictionary<string, object?>
                {
                    ["@type"] = "Offer",
                    ["url"] = baseUrl + ProductPathEscaped(p),
                    ["priceCurrency"] = "IRR",
                    ["price"] = Rial(p.Price),
                    ["availability"] = p.StockQuantity > 0 ? "https://schema.org/InStock" : "https://schema.org/OutOfStock",
                    ["itemCondition"] = "https://schema.org/NewCondition",
                    ["seller"] = new Dictionary<string, object?> { ["@id"] = baseUrl + "/#cafe" }
                }
            };
        }

        public static object Breadcrumbs(string baseUrl, params (string Name, string? Path)[] items) => new Dictionary<string, object?>
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "BreadcrumbList",
            ["itemListElement"] = items.Select((item, i) => new Dictionary<string, object?>
            {
                ["@type"] = "ListItem",
                ["position"] = i + 1,
                ["name"] = item.Name,
                ["item"] = item.Path is null ? null : Absolute(baseUrl, item.Path)
            }).ToArray()
        };
        #endregion
    }

    // Adds a JSON-LD block to the page (rendered in <head> by the layout).
    public static class ViewDataSeoExtensions
    {
        public static void AddJsonLd(this Microsoft.AspNetCore.Mvc.ViewFeatures.ViewDataDictionary viewData, object data)
        {
            if (viewData["JsonLd"] is not List<string> list)
            {
                list = new List<string>();
                viewData["JsonLd"] = list;
            }
            list.Add(Seo.ToJsonLd(data));
        }
    }
}
