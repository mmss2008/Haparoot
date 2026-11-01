using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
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
        private readonly HaparotContext _context;
        private readonly ILogger<CartServices> _logger;

        public CartServices(HaparotContext context, ILogger<CartServices> logger)
        {
            _context = context;
            _logger = logger;
        }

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
                _logger.LogError(ex, "Failed to create cart.");
                return false;
            }
        }

        public async Task<Cart?> GetCartById(int id)
        {
            try
            {
               
                return await _context.Carts.FirstOrDefaultAsync(c => c.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get cart {CartId}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Cart>> GetCarts()
        {
            try
            {
                var carts = await _context.Carts.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} carts successfully.", carts.Count);
                return carts;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve carts.");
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
                _logger.LogError(ex, "Failed to edit cart {CartId}.", cart.Id);
                return false;
            }
        }

        public async Task<bool> DeleteCart(int id)
        {
            try
            {
                var cart = await _context.Carts.FirstOrDefaultAsync(c => c.Id == id);
                if (cart is null)
                {
                    _logger.LogWarning("Cart {CartId} not found for delete.", id);
                    return false;
                }

                cart.IsDeleted = true; 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete cart {CartId}.", id);
                return false;
            }
        }
    }

}
