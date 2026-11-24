using HaparootSpaceDataLayer.DTOs;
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

        #region Storefront
        Task<IReadOnlyList<Product>> GetShopProducts(ProductGroupType kind, string? search);
        Task<IReadOnlyList<Product>> GetFeatured(ProductGroupType kind, int take);
        Task<Product?> GetPublicProduct(int id);
        // Cafe menu grouped as tab -> category -> items, used by the Blazor menu.
        Task<IReadOnlyList<MenuSectionDto>> GetCafeMenu();
        #endregion

        #region Admin
        Task<IReadOnlyList<Product>> GetProductsForAdmin(int? groupId, string? search);
        Task<IReadOnlyList<string>> GetMenuSections();
        Task<IReadOnlyList<string>> GetMenuCategories();
        #endregion
    }
}
