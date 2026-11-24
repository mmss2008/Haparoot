using HaparootSpace.Infrastructure;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.AspNetCore.Mvc;

namespace HaparootSpace.Controllers
{
    // BakeryShop = «خوردنی فروشی», AccessoryShop = «خنزر پنزر فروشی» (UI names only).
    public class ShopController : Controller
    {
        private readonly IProduct _products;

        public ShopController(IProduct products)
        {
            _products = products;
        }

        [HttpGet("bakery")]
        public async Task<IActionResult> Bakery(string? q) => View("List", new ShopPageViewModel
        {
            Kind = ProductGroupType.BakeryProducts,
            Title = "خوردنی فروشی",
            Subtitle = "کیک، کوکی و هرچی که دلت بخواد؛ تازه از فر هپروت",
            Accent = "orange",
            Search = q,
            Products = await _products.GetShopProducts(ProductGroupType.BakeryProducts, q)
        });

        [HttpGet("accessory")]
        public async Task<IActionResult> Accessory(string? q) => View("List", new ShopPageViewModel
        {
            Kind = ProductGroupType.AccessoryProducts,
            Title = "خنزر پنزر فروشی",
            Subtitle = "استیکر، ماگ، پیکسل و کلی خرت‌وپرت دوست‌داشتنی",
            Accent = "red",
            Search = q,
            Products = await _products.GetShopProducts(ProductGroupType.AccessoryProducts, q)
        });

        // /product/12/کیک-خامه-شکلاتی (the slug is for people and search engines; the id decides).
        [HttpGet("product/{id:int}/{slug?}")]
        public async Task<IActionResult> Details(int id, string? slug)
        {
            var product = await _products.GetPublicProduct(id);
            if (product is null || product.ProductGroupId == ProductGroupIds.Cafe)
                return NotFound();

            // Old or wrong slug -> one canonical address (301), so links never split ranking.
            if (!string.Equals(slug, PersianText.Slug(product.Name), StringComparison.Ordinal))
                return RedirectPermanent(Seo.ProductPathEscaped(product));

            return View(product);
        }
    }
}
