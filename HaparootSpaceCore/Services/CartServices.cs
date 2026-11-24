using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class CartServices : ICart
    {
        public const int MaxQuantityPerItem = 20;

        private readonly HaparotContext _context;
        private readonly ILogger<CartServices> _logger;

        public CartServices(HaparotContext context, ILogger<CartServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region CRUDServices
        public async Task<bool> CreateCart(Cart cart)
        {
            try
            {
                _context.Carts.Add(cart);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Cart.");
                return false;
            }
        }

        public async Task<Cart?> GetCartById(int id)
        {
            try
            {
                return await _context.Carts
                    .Include(c => c.Items).ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Cart {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Cart>> GetCarts()
        {
            try
            {
                var items = await _context.Carts.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Carts successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Carts.");
                return Enumerable.Empty<Cart>();
            }
        }

        public async Task<bool> EditCart(Cart cart)
        {
            try
            {
                _context.Carts.Update(cart);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit Cart {Id}.", cart.Id);
                return false;
            }
        }

        public async Task<bool> DeleteCart(int id)
        {
            try
            {
                var cart = await _context.Carts.FirstOrDefaultAsync(x => x.Id == id);
                if (cart is null)
                {
                    _logger.LogWarning("Cart {Id} not found for delete.", id);
                    return false;
                }

                cart.IsDeleted = true; // soft delete, matches the query filter
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Cart {Id}.", id);
                return false;
            }
        }
        #endregion

        #region Shopping
        private async Task<Cart> GetOrCreateTrackedCart(Guid userId)
        {
            var cart = await _context.Carts
                .Include(c => c.Items).ThenInclude(i => i.Product).ThenInclude(p => p.ProductGroup)
                .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

            if (cart is not null)
                return cart;

            cart = new Cart { UserId = userId, CreatedAt = DateTime.UtcNow };
            _context.Carts.Add(cart);
            await _context.SaveChangesAsync();
            return cart;
        }

        public async Task<Cart> GetActiveCart(Guid userId)
        {
            try
            {
                var cart = await GetOrCreateTrackedCart(userId);

                // Items whose product was deleted/disabled are dropped, and prices are refreshed,
                // so the customer always sees what they will actually pay.
                var changed = false;
                foreach (var item in cart.Items.ToList())
                {
                    if (item.Product is null || item.Product.IsDeleted || !item.Product.IsAvailable)
                    {
                        item.IsDeleted = true;
                        cart.Items.Remove(item);
                        changed = true;
                    }
                    else if (item.UnitPrice != item.Product.Price)
                    {
                        item.UnitPrice = item.Product.Price;
                        changed = true;
                    }
                }
                if (changed)
                    await _context.SaveChangesAsync();

                return cart;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load active cart.");
                return new Cart { UserId = userId };
            }
        }

        public async Task<int> GetActiveCartCount(Guid userId)
        {
            try
            {
                return await _context.CartItems
                    .Where(i => i.Cart.UserId == userId && !i.Cart.IsCheckedOut && !i.Cart.IsDeleted)
                    .SumAsync(i => (int?)i.Quantity) ?? 0;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to count cart items.");
                return 0;
            }
        }

        public async Task<CartActionResult> AddToCart(Guid userId, int productId, int quantity)
        {
            try
            {
                quantity = Math.Clamp(quantity, 1, MaxQuantityPerItem);

                var product = await _context.Products.FirstOrDefaultAsync(p => p.Id == productId);
                if (product is null)
                    return CartActionResult.NotFound;

                // The cafe menu is for ordering at the counter; only the two shops sell online.
                if (!product.IsAvailable || product.ProductGroupId == ProductGroupIds.Cafe)
                    return CartActionResult.Unavailable;

                var cart = await GetOrCreateTrackedCart(userId);
                var item = cart.Items.FirstOrDefault(i => i.ProductId == productId);
                var newQuantity = Math.Min((item?.Quantity ?? 0) + quantity, MaxQuantityPerItem);

                if (newQuantity > product.StockQuantity)
                    return CartActionResult.OutOfStock;

                if (item is null)
                {
                    cart.Items.Add(new CartItem
                    {
                        ProductId = product.Id,
                        Quantity = newQuantity,
                        UnitPrice = product.Price
                    });
                }
                else
                {
                    item.Quantity = newQuantity;
                    item.UnitPrice = product.Price;
                }

                await _context.SaveChangesAsync();
                return CartActionResult.Ok;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to add Product {ProductId} to cart.", productId);
                return CartActionResult.Error;
            }
        }

        public async Task<CartActionResult> SetQuantity(Guid userId, int cartItemId, int quantity)
        {
            try
            {
                var item = await _context.CartItems
                    .Include(i => i.Product)
                    .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId && !i.Cart.IsCheckedOut);
                if (item is null)
                    return CartActionResult.NotFound;

                if (quantity <= 0)
                {
                    item.IsDeleted = true;
                    await _context.SaveChangesAsync();
                    return CartActionResult.Ok;
                }

                quantity = Math.Min(quantity, MaxQuantityPerItem);
                if (quantity > item.Product.StockQuantity)
                    return CartActionResult.OutOfStock;

                item.Quantity = quantity;
                item.UnitPrice = item.Product.Price;
                await _context.SaveChangesAsync();
                return CartActionResult.Ok;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change quantity of CartItem {Id}.", cartItemId);
                return CartActionResult.Error;
            }
        }

        public async Task<bool> RemoveItem(Guid userId, int cartItemId)
        {
            try
            {
                var item = await _context.CartItems
                    .FirstOrDefaultAsync(i => i.Id == cartItemId && i.Cart.UserId == userId && !i.Cart.IsCheckedOut);
                if (item is null)
                    return false;

                item.IsDeleted = true;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove CartItem {Id}.", cartItemId);
                return false;
            }
        }
        #endregion
    }
}
