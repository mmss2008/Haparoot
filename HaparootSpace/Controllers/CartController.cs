using HaparootSpace.Infrastructure;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HaparootSpace.Controllers
{
    [Authorize]
    [Route("cart")]
    [EnableRateLimiting(RateLimits.Cart)]
    public class CartController : Controller
    {
        private readonly ICart _cart;
        private readonly IOrder _orders;
        private readonly IUser _users;

        public CartController(ICart cart, IOrder orders, IUser users)
        {
            _cart = cart;
            _orders = orders;
            _users = users;
        }

        private Guid UserId => User.GetUserId() ?? throw new UnauthorizedAccessException();
        private bool IsFetch => Request.Headers.XRequestedWith == "fetch";

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            var cart = await _cart.GetActiveCart(UserId);
            var user = await _users.GetUserById(UserId);
            ViewBag.Checkout = new CheckoutViewModel { DeliveryAddress = user?.Address };
            return View(cart);
        }

        [AllowAnonymous]
        [HttpPost("add")]
        public async Task<IActionResult> Add(int productId, int quantity = 1, string? returnUrl = null)
        {
            var back = Url.IsLocalUrl(returnUrl) ? returnUrl! : $"/product/{productId}";

            if (User.GetUserId() is not Guid userId)
            {
                var loginUrl = $"/login?returnUrl={Uri.EscapeDataString(back)}";
                if (IsFetch)
                    return StatusCode(StatusCodes.Status401Unauthorized, new { ok = false, login = loginUrl });
                TempData["info"] = "برای خرید اول وارد شو؛ فقط یه کد پیامکی لازمه 🌼";
                return Redirect(loginUrl);
            }

            var result = await _cart.AddToCart(userId, productId, quantity);
            var message = result switch
            {
                CartActionResult.Ok => "به سبد خرید اضافه شد 🛒",
                CartActionResult.OutOfStock => "بیشتر از این تعداد موجود نداریم.",
                CartActionResult.Unavailable => "این محصول فعلاً قابل سفارش نیست.",
                CartActionResult.NotFound => "محصول پیدا نشد.",
                _ => "یه مشکلی پیش اومد، دوباره امتحان کن."
            };

            if (IsFetch)
                return Json(new { ok = result == CartActionResult.Ok, message, count = await _cart.GetActiveCartCount(userId) });

            TempData[result == CartActionResult.Ok ? "ok" : "err"] = message;
            return Redirect(back);
        }

        [HttpPost("update")]
        public async Task<IActionResult> Update(int itemId, int quantity)
        {
            var result = await _cart.SetQuantity(UserId, itemId, quantity);
            if (result == CartActionResult.OutOfStock)
                TempData["err"] = "بیشتر از این تعداد موجود نداریم.";
            else if (result != CartActionResult.Ok)
                TempData["err"] = "تغییر انجام نشد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("remove")]
        public async Task<IActionResult> Remove(int itemId)
        {
            if (await _cart.RemoveItem(UserId, itemId))
                TempData["ok"] = "از سبد حذف شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("checkout")]
        public async Task<IActionResult> Checkout(CheckoutViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["err"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
                return RedirectToAction(nameof(Index));
            }

            var order = await _orders.Checkout(UserId, model);
            if (order is null)
            {
                TempData["err"] = "ثبت سفارش انجام نشد؛ موجودی یکی از محصولات تغییر کرده. سبد را دوباره ببین.";
                return RedirectToAction(nameof(Index));
            }
            return RedirectToAction(nameof(Done), new { id = order.Id });
        }

        [HttpGet("done/{id:int}")]
        public async Task<IActionResult> Done(int id)
        {
            var order = await _orders.GetOrderForUser(UserId, id);
            if (order is null)
                return NotFound();
            return View(order);
        }
    }
}
