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
    public class OrderItemServices : IOrderItem
    {
        private readonly HaparotContext _context;
        private readonly ILogger<OrderItemServices> _logger;

        public OrderItemServices(HaparotContext context, ILogger<OrderItemServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreateOrderItem(OrderItem orderItem)
        {
            try
            {
                _context.OrderItems.Add(orderItem);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create OrderItem.");
                return false;
            }
        }

        public async Task<OrderItem?> GetOrderItemById(int id)
        {
            try
            {
                return await _context.OrderItems.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get OrderItem {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<OrderItem>> GetOrderItems()
        {
            try
            {
                var items = await _context.OrderItems.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} OrderItems successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve OrderItems.");
                return Enumerable.Empty<OrderItem>();
            }
        }

        public async Task<bool> EditOrderItem(OrderItem orderItem)
        {
            try
            {
                _context.OrderItems.Update(orderItem);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit OrderItem {Id}.", orderItem.Id);
                return false;
            }
        }

        public async Task<bool> DeleteOrderItem(int id)
        {
            try
            {
                var orderItem = await _context.OrderItems.FirstOrDefaultAsync(x => x.Id == id);
                if (orderItem is null)
                {
                    _logger.LogWarning("OrderItem {Id} not found for delete.", id);
                    return false;
                }

                orderItem.IsDeleted = true; 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete OrderItem {Id}.", id);
                return false;
            }
        }
    }
}
