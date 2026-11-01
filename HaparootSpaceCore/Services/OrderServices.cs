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
    public class OrderServices : IOrder
    {
        private readonly HaparotContext _context;
        private readonly ILogger<OrderServices> _logger;

        public OrderServices(HaparotContext context, ILogger<OrderServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreateOrder(Order order)
        {
            try
            {
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Order.");
                return false;
            }
        }

        public async Task<Order?> GetOrderById(int id)
        {
            try
            {
                return await _context.Orders.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Order {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Order>> GetOrders()
        {
            try
            {
                var items = await _context.Orders.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Orders successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Orders.");
                return Enumerable.Empty<Order>();
            }
        }

        public async Task<bool> EditOrder(Order order)
        {
            try
            {
                _context.Orders.Update(order);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit Order {Id}.", order.Id);
                return false;
            }
        }

        public async Task<bool> DeleteOrder(int id)
        {
            try
            {
                var order = await _context.Orders.FirstOrDefaultAsync(x => x.Id == id);
                if (order is null)
                {
                    _logger.LogWarning("Order {Id} not found for delete.", id);
                    return false;
                }

                order.IsDeleted = true; 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Order {Id}.", id);
                return false;
            }
        }
    }
}
