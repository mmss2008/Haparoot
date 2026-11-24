using HaparootSpace.Infrastructure;
using HaparootSpaceCore.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace HaparootSpace.ViewComponents
{
    public class CartBadgeViewComponent : ViewComponent
    {
        private readonly ICart _cart;

        public CartBadgeViewComponent(ICart cart)
        {
            _cart = cart;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var id = UserClaimsPrincipal.GetUserId();
            var count = id is null ? 0 : await _cart.GetActiveCartCount(id.Value);
            return View(count);
        }
    }
}
