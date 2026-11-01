using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface ICartItem
    {
        #region CRUDServices
        Task<bool> CreateCartItem(CartItem cartItem);
        Task<CartItem?> GetCartItemById(int id);
        Task<IEnumerable<CartItem>> GetCartItems();
        Task<bool> EditCartItem(CartItem cartItem);
        Task<bool> DeleteCartItem(int id);
        #endregion
    }
}
