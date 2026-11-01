using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IOrderItem
    {
        #region CRUDServices
        Task<bool> CreateOrderItem(OrderItem orderItem);
        Task<OrderItem?> GetOrderItemById(int id);
        Task<IEnumerable<OrderItem>> GetOrderItems();
        Task<bool> EditOrderItem(OrderItem orderItem);
        Task<bool> DeleteOrderItem(int id);
        #endregion
    }
}
