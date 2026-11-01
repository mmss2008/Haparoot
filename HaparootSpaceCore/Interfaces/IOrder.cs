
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
    }
}
