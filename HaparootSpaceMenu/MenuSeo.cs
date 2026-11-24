using HaparootSpaceDataLayer.DTOs;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;

namespace HaparootSpaceMenu
{
    // schema.org Menu for search engines (rendered as JSON-LD in the page head).
    public static class MenuSeo
    {
        private static readonly JsonSerializerOptions Options = new()
        {
            // Escapes < > & ' " so the JSON can never close the <script> element; Persian stays readable.
            Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        private static string Rial(decimal toman) => (decimal.Round(toman, 0) * 10).ToString(CultureInfo.InvariantCulture);

        public static string MenuJsonLd(string menuUrl, IReadOnlyList<MenuSectionDto> sections)
        {
            var data = new Dictionary<string, object?>
            {
                ["@context"] = "https://schema.org",
                ["@type"] = "Menu",
                ["name"] = "منوی کافه هپروت",
                ["url"] = menuUrl,
                ["inLanguage"] = "fa-IR",
                ["hasMenuSection"] = sections.Select(s => new Dictionary<string, object?>
                {
                    ["@type"] = "MenuSection",
                    ["name"] = s.Name,
                    ["hasMenuSection"] = s.Categories.Select(c => new Dictionary<string, object?>
                    {
                        ["@type"] = "MenuSection",
                        ["name"] = c.Name,
                        ["hasMenuItem"] = c.Items.Select(p => new Dictionary<string, object?>
                        {
                            ["@type"] = "MenuItem",
                            ["name"] = p.Name,
                            ["description"] = !string.IsNullOrWhiteSpace(p.Description) ? p.Description : (p.MenuCategory ?? c.Name),
                            ["offers"] = new Dictionary<string, object?>
                            {
                                ["@type"] = "Offer",
                                ["price"] = Rial(p.Price),
                                ["priceCurrency"] = "IRR"
                            }
                        }).ToArray()
                    }).ToArray()
                }).ToArray()
            };
            return "<script type=\"application/ld+json\">" + JsonSerializer.Serialize(data, Options) + "</script>";
        }
    }
}
