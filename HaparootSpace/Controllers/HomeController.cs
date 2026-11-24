using HaparootSpace.Infrastructure;
using HaparootSpace.Models;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace HaparootSpace.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProduct _products;
        private readonly ICollabRequest _collab;
        private readonly SiteOptions _site;

        public HomeController(IProduct products, ICollabRequest collab, IOptions<SiteOptions> site)
        {
            _products = products;
            _collab = collab;
            _site = site.Value;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var model = new HomePageViewModel
            {
                BakeryPicks = await _products.GetFeatured(ProductGroupType.BakeryProducts, 10),
                AccessoryPicks = await _products.GetFeatured(ProductGroupType.AccessoryProducts, 10),
                CafePicks = await _products.GetFeatured(ProductGroupType.CafeProducts, 10)
            };
            return View(model);
        }

        [HttpGet("about")]
        public IActionResult About() => View();

        [HttpGet("location")]
        public IActionResult Location() => View(_site);

        // The cafe menu is the Blazor app (HaparootSpaceMenu), hosted under /menu/ on the server.
        [HttpGet("cafe-menu")]
        public IActionResult Menu() => Redirect(_site.MenuUrl);

        [HttpPost("collab")]
        [EnableRateLimiting(RateLimits.Forms)]
        public async Task<IActionResult> Collab([Bind(Prefix = "Collab")] CollabFormViewModel model)
        {
            // Honeypot filled in => a bot. Pretend everything went fine.
            if (!string.IsNullOrEmpty(model.Website))
            {
                TempData["ok"] = "پیامت رسید! به‌زودی باهات تماس می‌گیریم 🌼";
                return Redirect("/#collab");
            }

            if (!ModelState.IsValid)
            {
                TempData["err"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault()
                                  ?? "فرم را کامل کن.";
                return Redirect("/#collab");
            }

            var result = await _collab.Submit(model, HttpContext.ClientIp());
            if (result == CollabSubmitResult.Saved)
                TempData["ok"] = "پیامت رسید! به‌زودی باهات تماس می‌گیریم 🌼";
            else if (result == CollabSubmitResult.TooMany)
                TempData["err"] = "امروز به اندازه کافی پیام دادی؛ فردا دوباره امتحان کن.";
            else
                TempData["err"] = "ارسال نشد، کمی بعد دوباره امتحان کن.";
            return Redirect("/#collab");
        }

        [Route("error")]
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [Route("status/{code:int}")]
        public IActionResult Status(int code)
        {
            Response.StatusCode = code is >= 400 and < 600 ? code : 404;
            return View(Response.StatusCode);
        }
    }
}
