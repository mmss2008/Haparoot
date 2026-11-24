using HaparootSpace.Infrastructure;
using HaparootSpace.Models;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaparootSpace.Controllers
{
    // Admin page: products (all three shops), orders and collab messages. Admins and super admins.
    [Authorize(Policy = Policies.Staff)]
    [Route("admin")]
    public class AdminController : Controller
    {
        private readonly IProduct _products;
        private readonly IProductGroup _groups;
        private readonly IOrder _orders;
        private readonly ICollabRequest _collab;
        private readonly ImageUploadService _images;
        private readonly ILogger<AdminController> _logger;

        public AdminController(IProduct products, IProductGroup groups, IOrder orders, ICollabRequest collab,
            ImageUploadService images, ILogger<AdminController> logger)
        {
            _products = products;
            _groups = groups;
            _orders = orders;
            _collab = collab;
            _images = images;
            _logger = logger;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index() => View(await _orders.GetDashboard());

        #region Products
        [HttpGet("products")]
        public async Task<IActionResult> Products(int? group, string? q) => View(new AdminProductsViewModel
        {
            GroupId = group,
            Search = q,
            Products = await _products.GetProductsForAdmin(group, q)
        });

        private async Task<ProductFormPageViewModel> FormPage(ProductEditViewModel form) => new()
        {
            Form = form,
            Groups = (await _groups.GetProductGroups()).ToList(),
            Sections = await _products.GetMenuSections(),
            Categories = await _products.GetMenuCategories()
        };

        [HttpGet("products/new")]
        public async Task<IActionResult> NewProduct(int group = 3) =>
            View("ProductForm", await FormPage(new ProductEditViewModel { ProductGroupId = group, StockQuantity = 10 }));

        [HttpGet("products/{id:int}/edit")]
        public async Task<IActionResult> EditProduct(int id)
        {
            var p = await _products.GetProductById(id);
            if (p is null)
                return NotFound();

            return View("ProductForm", await FormPage(new ProductEditViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Description = p.Description,
                Price = p.Price,
                SecondaryPrice = p.SecondaryPrice,
                ProductGroupId = p.ProductGroupId,
                StockQuantity = p.StockQuantity,
                IsAvailable = p.IsAvailable,
                IsFeatured = p.IsFeatured,
                MenuSection = p.MenuSection,
                MenuCategory = p.MenuCategory,
                IsHot = p.IsHot,
                IsCold = p.IsCold,
                SortOrder = p.SortOrder,
                Sku = p.Sku,
                ImageUrl = p.ImageUrl
            }));
        }

        [HttpPost("products/save")]
        [RequestSizeLimit(ImageUploadService.MaxBytes + 512 * 1024)]
        public async Task<IActionResult> SaveProduct([Bind(Prefix = "Form")] ProductEditViewModel form)
        {
            var groups = (await _groups.GetProductGroups()).Select(g => g.Id).ToHashSet();
            if (!groups.Contains(form.ProductGroupId))
                ModelState.AddModelError(nameof(form.ProductGroupId), "بخش انتخاب‌شده معتبر نیست.");

            if (!ModelState.IsValid)
                return View("ProductForm", await FormPage(form));

            var product = form.Id == 0 ? new Product() : await _products.GetProductById(form.Id);
            if (product is null)
                return NotFound();

            // Mapping by hand (no model binding onto the entity) so nothing else can be overwritten.
            product.Name = form.Name.Trim();
            product.Description = string.IsNullOrWhiteSpace(form.Description) ? null : form.Description.Trim();
            product.Price = form.Price;
            product.SecondaryPrice = form.SecondaryPrice;
            product.ProductGroupId = form.ProductGroupId;
            product.StockQuantity = form.StockQuantity;
            product.IsAvailable = form.IsAvailable;
            product.IsFeatured = form.IsFeatured;
            product.MenuSection = string.IsNullOrWhiteSpace(form.MenuSection) ? null : form.MenuSection.Trim();
            product.MenuCategory = string.IsNullOrWhiteSpace(form.MenuCategory) ? null : form.MenuCategory.Trim();
            product.IsHot = form.IsHot;
            product.IsCold = form.IsCold;
            product.SortOrder = form.SortOrder;
            product.Sku = string.IsNullOrWhiteSpace(form.Sku) ? null : form.Sku.Trim();

            if (form.RemoveImage && product.ImageUrl is not null)
            {
                _images.DeleteIfUploaded(product.ImageUrl);
                product.ImageUrl = null;
            }

            if (form.Image is { Length: > 0 })
            {
                var upload = await _images.SaveProductImage(form.Image);
                if (!upload.Ok)
                {
                    ModelState.AddModelError("Form.Image", upload.Error!);
                    form.ImageUrl = product.ImageUrl;
                    return View("ProductForm", await FormPage(form));
                }
                _images.DeleteIfUploaded(product.ImageUrl);
                product.ImageUrl = upload.Url;
            }

            var ok = form.Id == 0 ? await _products.CreateProduct(product) : await _products.EditProduct(product);
            if (!ok)
            {
                ModelState.AddModelError("", "ذخیره انجام نشد (ممکن است همزمان تغییر کرده باشد). دوباره امتحان کن.");
                return View("ProductForm", await FormPage(form));
            }

            _logger.LogInformation("Product {Id} saved by {User}.", product.Id, User.GetUserId());
            TempData["ok"] = $"«{product.Name}» ذخیره شد ✔";
            return RedirectToAction(nameof(Products), new { group = product.ProductGroupId });
        }

        [HttpPost("products/{id:int}/toggle")]
        public async Task<IActionResult> ToggleProduct(int id)
        {
            var p = await _products.GetProductById(id);
            if (p is null)
                return NotFound();
            p.IsAvailable = !p.IsAvailable;
            TempData[await _products.EditProduct(p) ? "ok" : "err"] = p.IsAvailable ? "محصول فعال شد." : "محصول از دسترس خارج شد.";
            return RedirectToAction(nameof(Products), new { group = p.ProductGroupId });
        }

        [HttpPost("products/{id:int}/delete")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var p = await _products.GetProductById(id);
            if (p is null)
                return NotFound();
            if (await _products.DeleteProduct(id))
            {
                _logger.LogInformation("Product {Id} deleted by {User}.", id, User.GetUserId());
                TempData["ok"] = $"«{p.Name}» حذف شد.";
            }
            else
                TempData["err"] = "حذف انجام نشد.";
            return RedirectToAction(nameof(Products), new { group = p.ProductGroupId });
        }
        #endregion

        #region Orders
        [HttpGet("orders")]
        public async Task<IActionResult> Orders(OrderStatus? status) => View(new AdminOrdersViewModel
        {
            Status = status,
            Orders = (await _orders.GetOrdersForAdmin(status)).ToList()
        });

        [HttpGet("orders/{id:int}")]
        public async Task<IActionResult> Order(int id)
        {
            var order = await _orders.GetOrderWithDetails(id);
            return order is null ? NotFound() : View(order);
        }

        [HttpPost("orders/{id:int}/status")]
        public async Task<IActionResult> OrderStatusChange(int id, OrderStatus status)
        {
            if (await _orders.SetStatus(id, status))
            {
                _logger.LogInformation("Order {Id} set to {Status} by {User}.", id, status, User.GetUserId());
                TempData["ok"] = $"وضعیت سفارش: {UiText.Status(status)}";
            }
            else
                TempData["err"] = "تغییر وضعیت انجام نشد (شاید موجودی کافی نیست).";
            return RedirectToAction(nameof(Order), new { id });
        }
        #endregion

        #region Collab
        [HttpGet("collab")]
        public async Task<IActionResult> Collab() => View((await _collab.GetAll()).ToList());

        [HttpPost("collab/{id:int}/read")]
        public async Task<IActionResult> CollabRead(int id)
        {
            await _collab.MarkRead(id);
            return RedirectToAction(nameof(Collab));
        }

        [HttpPost("collab/{id:int}/delete")]
        public async Task<IActionResult> CollabDelete(int id)
        {
            TempData[await _collab.Delete(id) ? "ok" : "err"] = "پیام حذف شد.";
            return RedirectToAction(nameof(Collab));
        }
        #endregion
    }
}
