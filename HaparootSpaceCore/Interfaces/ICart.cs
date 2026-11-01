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
        Task<Cart> GetCartById(int id);
        Task<IEnumerable<Cart>> GetCarts();
        Task<bool> EditCart (Cart cart);
        Task<bool> DeleteCart(int id);
        #endregion
    }
}
