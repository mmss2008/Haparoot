using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class ProductGroupServices : IProductGroup
    {
        private readonly HaparotContext _context;
        private readonly ILogger<ProductGroupServices> _logger;

        public ProductGroupServices(HaparotContext context, ILogger<ProductGroupServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreateProductGroup(ProductGroup productGroup)
        {
            try
            {
                _context.ProductGroups.Add(productGroup);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create ProductGroup.");
                return false;
            }
        }

        public async Task<ProductGroup?> GetProductGroupById(int id)
        {
            try
            {
                return await _context.ProductGroups.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get ProductGroup {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<ProductGroup>> GetProductGroups()
        {
            try
            {
                var items = await _context.ProductGroups.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} ProductGroups successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve ProductGroups.");
                return Enumerable.Empty<ProductGroup>();
            }
        }

        public async Task<bool> EditProductGroup(ProductGroup productGroup)
        {
            try
            {
                _context.ProductGroups.Update(productGroup);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit ProductGroup {Id}.", productGroup.Id);
                return false;
            }
        }

        public async Task<bool> DeleteProductGroup(int id)
        {
            try
            {
                var productGroup = await _context.ProductGroups.FirstOrDefaultAsync(x => x.Id == id);
                if (productGroup is null)
                {
                    _logger.LogWarning("ProductGroup {Id} not found for delete.", id);
                    return false;
                }

                productGroup.IsDeleted = true; // soft delete, matches the query filter
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete ProductGroup {Id}.", id);
                return false;
            }
        }
    }
}
