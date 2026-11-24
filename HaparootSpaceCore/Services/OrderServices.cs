using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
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

        #region CRUDServices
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

                order.IsDeleted = true; // soft delete, matches the query filter
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Order {Id}.", id);
                return false;
            }
        }
        #endregion

        #region Customer
        private static string NewTrackingCode()
        {
            // No look-alike characters (0/O, 1/I) so it is easy to read out loud.
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            Span<char> chars = stackalloc char[8];
            for (var i = 0; i < chars.Length; i++)
                chars[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            return "HP-" + new string(chars);
        }

        public async Task<Order?> Checkout(Guid userId, CheckoutViewModel model)
        {
            await using var tx = await _context.Database.BeginTransactionAsync();
            try
            {
                var cart = await _context.Carts
                    .Include(c => c.Items).ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(c => c.UserId == userId && !c.IsCheckedOut);

                if (cart is null || cart.Items.Count == 0)
                    return null;

                var order = new Order
                {
                    UserId = userId,
                    Status = OrderStatus.PendingPayment,
                    TrackingCode = NewTrackingCode(),
                    DeliveryAddress = model.DeliveryAddress?.Trim(),
                    CustomerNote = model.CustomerNote?.Trim(),
                    CreatedAt = DateTime.UtcNow
                };

                foreach (var item in cart.Items)
                {
                    var product = item.Product;
                    if (product.IsDeleted || !product.IsAvailable || product.StockQuantity < item.Quantity)
                    {
                        _logger.LogInformation("Checkout stopped: Product {Id} is no longer available in that quantity.", product.Id);
                        await tx.RollbackAsync();
                        return null;
                    }

                    // Prices are taken from the product right now, never from the client.
                    product.StockQuantity -= item.Quantity;
                    order.Items.Add(new OrderItem
                    {
                        ProductId = product.Id,
                        ProductNameSnapshot = product.Name,
                        Quantity = item.Quantity,
                        UnitPrice = product.Price
                    });
                }

                cart.IsCheckedOut = true;
                _context.Orders.Add(order);
                await _context.SaveChangesAsync();
                await tx.CommitAsync();
                return order;
            }
            catch (Exception ex)
            {
                await tx.RollbackAsync();
                _logger.LogError(ex, "Checkout failed.");
                return null;
            }
        }

        public async Task<IEnumerable<Order>> GetOrdersByUser(Guid userId)
        {
            try
            {
                return await _context.Orders
                    .AsNoTracking()
                    .Include(o => o.Items)
                    .Where(o => o.UserId == userId)
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(100)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load orders of a user.");
                return Enumerable.Empty<Order>();
            }
        }

        public async Task<Order?> GetOrderForUser(Guid userId, int orderId)
        {
            try
            {
                return await _context.Orders
                    .AsNoTracking()
                    .Include(o => o.Items)
                    .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == userId);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Order {Id} for user.", orderId);
                return null;
            }
        }
        #endregion

        #region Admin
        public async Task<IEnumerable<Order>> GetOrdersForAdmin(OrderStatus? status, int take = 200)
        {
            try
            {
                var query = _context.Orders
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(o => !o.IsDeleted)
                    .Include(o => o.User)
                    .Include(o => o.Items)
                    .AsQueryable();

                if (status.HasValue)
                    query = query.Where(o => o.Status == status.Value);

                return await query
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(Math.Clamp(take, 1, 1000))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load orders for admin.");
                return Enumerable.Empty<Order>();
            }
        }

        public async Task<Order?> GetOrderWithDetails(int id)
        {
            try
            {
                return await _context.Orders
                    .AsNoTracking()
                    .IgnoreQueryFilters()
                    .Where(o => !o.IsDeleted)
                    .Include(o => o.User)
                    .Include(o => o.Items)
                    .Include(o => o.Payments)
                    .FirstOrDefaultAsync(o => o.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load Order {Id}.", id);
                return null;
            }
        }

        public async Task<bool> SetStatus(int orderId, OrderStatus status)
        {
            try
            {
                if (!Enum.IsDefined(status))
                    return false;

                var order = await _context.Orders
                    .Include(o => o.Items).ThenInclude(i => i.Product)
                    .FirstOrDefaultAsync(o => o.Id == orderId);
                if (order is null)
                    return false;

                // Cancelling gives the reserved stock back (only once).
                if (status == OrderStatus.Cancelled && order.Status != OrderStatus.Cancelled)
                {
                    foreach (var item in order.Items)
                        item.Product.StockQuantity += item.Quantity;
                }
                else if (order.Status == OrderStatus.Cancelled && status != OrderStatus.Cancelled)
                {
                    foreach (var item in order.Items)
                    {
                        if (item.Product.StockQuantity < item.Quantity)
                            return false; // not enough stock to re-open this order
                        item.Product.StockQuantity -= item.Quantity;
                    }
                }

                order.Status = status;
                order.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change status of Order {Id}.", orderId);
                return false;
            }
        }

        public async Task<DashboardViewModel> GetDashboard()
        {
            try
            {
                var todayUtc = HaparootSpaceDataLayer.Tools.PersianText.IranTodayStartUtc();
                var openStatuses = new[] { OrderStatus.PendingPayment, OrderStatus.Paid, OrderStatus.Preparing, OrderStatus.Ready };

                var todayOrders = await _context.Orders
                    .AsNoTracking()
                    .Include(o => o.Items)
                    .Where(o => o.CreatedAt >= todayUtc && o.Status != OrderStatus.Cancelled)
                    .ToListAsync();

                return new DashboardViewModel
                {
                    ProductsCount = await _context.Products.CountAsync(),
                    OpenOrdersCount = await _context.Orders.CountAsync(o => openStatuses.Contains(o.Status)),
                    TodayOrdersCount = todayOrders.Count,
                    TodayRevenue = todayOrders.Sum(o => o.TotalPrice), // summed in memory (decimal)
                    UsersCount = await _context.Users.CountAsync(),
                    UnreadCollabCount = await _context.CollabRequests.CountAsync(c => !c.IsRead),
                    LatestOrders = await _context.Orders
                        .AsNoTracking()
                        .Include(o => o.User)
                        .Include(o => o.Items)
                        .OrderByDescending(o => o.CreatedAt)
                        .Take(8)
                        .ToListAsync()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build dashboard.");
                return new DashboardViewModel();
            }
        }
        #endregion
    }
}
