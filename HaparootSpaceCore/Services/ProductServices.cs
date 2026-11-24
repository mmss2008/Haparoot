using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class ProductServices : IProduct
    {
        private readonly HaparotContext _context;
        private readonly ILogger<ProductServices> _logger;

        public ProductServices(HaparotContext context, ILogger<ProductServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        #region CRUDServices
        public async Task<bool> CreateProduct(Product product)
        {
            try
            {
                _context.Products.Add(product);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Product.");
                return false;
            }
        }

        public async Task<Product?> GetProductById(int id)
        {
            try
            {
                return await _context.Products.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Product {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Product>> GetProducts()
        {
            try
            {
                var items = await _context.Products.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Products successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Products.");
                return Enumerable.Empty<Product>();
            }
        }

        public async Task<bool> EditProduct(Product product)
        {
            try
            {
                product.UpdatedAt = DateTime.UtcNow;
                _context.Products.Update(product);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit Product {Id}.", product.Id);
                return false;
            }
        }

        public async Task<bool> DeleteProduct(int id)
        {
            try
            {
                var product = await _context.Products.FirstOrDefaultAsync(x => x.Id == id);
                if (product is null)
                {
                    _logger.LogWarning("Product {Id} not found for delete.", id);
                    return false;
                }

                product.IsDeleted = true; // soft delete, matches the query filter
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Product {Id}.", id);
                return false;
            }
        }
        #endregion

        #region Storefront
        private static string? CleanSearch(string? search)
        {
            if (string.IsNullOrWhiteSpace(search))
                return null;
            var s = search.Trim();
            return s.Length > 50 ? s[..50] : s;
        }

        private static int GroupId(ProductGroupType kind) => kind switch
        {
            ProductGroupType.CafeProducts => ProductGroupIds.Cafe,
            ProductGroupType.AccessoryProducts => ProductGroupIds.Accessory,
            _ => ProductGroupIds.Bakery
        };

        public async Task<IReadOnlyList<Product>> GetShopProducts(ProductGroupType kind, string? search)
        {
            try
            {
                var groupId = GroupId(kind);
                var query = _context.Products.AsNoTracking()
                    .Where(p => p.ProductGroupId == groupId && p.IsAvailable);

                var s = CleanSearch(search);
                if (s is not null)
                    query = query.Where(p => p.Name.Contains(s) || (p.Description != null && p.Description.Contains(s)));

                return await query.OrderBy(p => p.SortOrder).ThenByDescending(p => p.Id).Take(200).ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load shop products for {Kind}.", kind);
                return Array.Empty<Product>();
            }
        }

        public async Task<IReadOnlyList<Product>> GetFeatured(ProductGroupType kind, int take)
        {
            try
            {
                var groupId = GroupId(kind);
                var featured = await _context.Products.AsNoTracking()
                    .Where(p => p.ProductGroupId == groupId && p.IsAvailable && p.IsFeatured)
                    .OrderBy(p => p.SortOrder).ThenByDescending(p => p.Id)
                    .Take(take)
                    .ToListAsync();

                // Cafe items only appear on the home page when an admin marks them as featured.
                if (featured.Count > 0 || kind == ProductGroupType.CafeProducts)
                    return featured;

                // Nothing marked as featured yet: show the newest items instead of an empty slider.
                return await _context.Products.AsNoTracking()
                    .Where(p => p.ProductGroupId == groupId && p.IsAvailable)
                    .OrderBy(p => p.SortOrder).ThenByDescending(p => p.Id)
                    .Take(take)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load featured products for {Kind}.", kind);
                return Array.Empty<Product>();
            }
        }

        public async Task<Product?> GetPublicProduct(int id)
        {
            try
            {
                return await _context.Products.AsNoTracking()
                    .Include(p => p.ProductGroup)
                    .FirstOrDefaultAsync(p => p.Id == id && p.IsAvailable);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load public Product {Id}.", id);
                return null;
            }
        }

        public async Task<IReadOnlyList<MenuSectionDto>> GetCafeMenu()
        {
            try
            {
                var items = await _context.Products.AsNoTracking()
                    .Where(p => p.ProductGroupId == ProductGroupIds.Cafe && p.IsAvailable)
                    .OrderBy(p => p.SortOrder).ThenBy(p => p.Id)
                    .ToListAsync();

                // GroupBy keeps first-appearance order, so SortOrder also orders tabs and categories.
                return items
                    .GroupBy(p => string.IsNullOrWhiteSpace(p.MenuSection) ? "سایر" : p.MenuSection!.Trim())
                    .Select(section => new MenuSectionDto(
                        section.Key,
                        section
                            .GroupBy(p => string.IsNullOrWhiteSpace(p.MenuCategory) ? section.Key : p.MenuCategory!.Trim())
                            .Select(cat => new MenuCategoryDto(cat.Key, cat.ToList()))
                            .ToList()))
                    .ToList();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load the cafe menu.");
                return Array.Empty<MenuSectionDto>();
            }
        }
        #endregion

        #region Admin
        public async Task<IReadOnlyList<Product>> GetProductsForAdmin(int? groupId, string? search)
        {
            try
            {
                var query = _context.Products.AsNoTracking().Include(p => p.ProductGroup).AsQueryable();
                if (groupId.HasValue)
                    query = query.Where(p => p.ProductGroupId == groupId.Value);

                var s = CleanSearch(search);
                if (s is not null)
                    query = query.Where(p => p.Name.Contains(s) || (p.Sku != null && p.Sku.Contains(s)));

                return await query
                    .OrderBy(p => p.ProductGroupId).ThenBy(p => p.SortOrder).ThenBy(p => p.Id)
                    .Take(500)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load products for admin.");
                return Array.Empty<Product>();
            }
        }

        public async Task<IReadOnlyList<string>> GetMenuSections()
        {
            try
            {
                return await _context.Products.AsNoTracking()
                    .Where(p => p.MenuSection != null && p.MenuSection != "")
                    .Select(p => p.MenuSection!)
                    .Distinct()
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load menu sections.");
                return Array.Empty<string>();
            }
        }

        public async Task<IReadOnlyList<string>> GetMenuCategories()
        {
            try
            {
                return await _context.Products.AsNoTracking()
                    .Where(p => p.MenuCategory != null && p.MenuCategory != "")
                    .Select(p => p.MenuCategory!)
                    .Distinct()
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load menu categories.");
                return Array.Empty<string>();
            }
        }
        #endregion
    }
}
