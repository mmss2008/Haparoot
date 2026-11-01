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
    public class CartItemServices : ICartItem
    {
        private readonly HaparotContext _context;
        private readonly ILogger<CartItemServices> _logger;

        public CartItemServices(HaparotContext context, ILogger<CartItemServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreateCartItem(CartItem cartItem)
        {
            try
            {
                _context.CartItems.Add(cartItem);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create CartItem.");
                return false;
            }
        }

        public async Task<CartItem?> GetCartItemById(int id)
        {
            try
            {
                return await _context.CartItems.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get CartItem {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<CartItem>> GetCartItems()
        {
            try
            {
                var items = await _context.CartItems.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} CartItems successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve CartItems.");
                return Enumerable.Empty<CartItem>();
            }
        }

        public async Task<bool> EditCartItem(CartItem cartItem)
        {
            try
            {
                _context.CartItems.Update(cartItem);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit CartItem {Id}.", cartItem.Id);
                return false;
            }
        }

        public async Task<bool> DeleteCartItem(int id)
        {
            try
            {
                var cartItem = await _context.CartItems.FirstOrDefaultAsync(x => x.Id == id);
                if (cartItem is null)
                {
                    _logger.LogWarning("CartItem {Id} not found for delete.", id);
                    return false;
                }

                cartItem.IsDeleted = true; 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete CartItem {Id}.", id);
                return false;
            }
        }
    }
}
