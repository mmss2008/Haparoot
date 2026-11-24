using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IOrder
    {
        #region CRUDServices
        Task<bool> CreateOrder(Order order);
        Task<Order?> GetOrderById(int id);
        Task<IEnumerable<Order>> GetOrders();
        Task<bool> EditOrder(Order order);
        Task<bool> DeleteOrder(int id);
        #endregion

        #region Customer
        // Turns the user's active cart into an order (prices frozen, stock reserved).
        Task<Order?> Checkout(Guid userId, CheckoutViewModel model);
        Task<IEnumerable<Order>> GetOrdersByUser(Guid userId);
        Task<Order?> GetOrderForUser(Guid userId, int orderId);
        #endregion

        #region Admin
        Task<IEnumerable<Order>> GetOrdersForAdmin(OrderStatus? status, int take = 200);
        Task<Order?> GetOrderWithDetails(int id);
        Task<bool> SetStatus(int orderId, OrderStatus status);
        Task<DashboardViewModel> GetDashboard();
        #endregion
    }
}
