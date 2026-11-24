using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface ICart
    {
        #region CRUDServices
        Task<bool> CreateCart(Cart cart);
        Task<Cart?> GetCartById(int id);
        Task<IEnumerable<Cart>> GetCarts();
        Task<bool> EditCart (Cart cart);
        Task<bool> DeleteCart(int id);
        #endregion

        #region Shopping
        // Every method below is scoped to the given user, so one user can never touch another user's cart.
        Task<Cart> GetActiveCart(Guid userId);
        Task<int> GetActiveCartCount(Guid userId);
        Task<CartActionResult> AddToCart(Guid userId, int productId, int quantity);
        Task<CartActionResult> SetQuantity(Guid userId, int cartItemId, int quantity);
        Task<bool> RemoveItem(Guid userId, int cartItemId);
        #endregion
    }
}
