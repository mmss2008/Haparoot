
using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IProduct
    {
        #region CRUDServices
        Task<bool> CreateProduct(Product product);
        Task<Product?> GetProductById(int id);
        Task<IEnumerable<Product>> GetProducts();
        Task<bool> EditProduct(Product product);
        Task<bool> DeleteProduct(int id);
        #endregion
    }
}
