using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IProductGroup
    {
        #region CRUDServices
        Task<bool> CreateProductGroup(ProductGroup productGroup);
        Task<ProductGroup?> GetProductGroupById(int id);
        Task<IEnumerable<ProductGroup>> GetProductGroups();
        Task<bool> EditProductGroup(ProductGroup productGroup);
        Task<bool> DeleteProductGroup(int id);
        #endregion
    }
}