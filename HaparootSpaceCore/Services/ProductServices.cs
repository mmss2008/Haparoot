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
    public class ProductServices : IProduct
    {
        private readonly HaparotContext _context;
        private readonly ILogger<ProductServices> _logger;

        public ProductServices(HaparotContext context, ILogger<ProductServices> logger)
        {
            _context = context;
            _logger = logger;
        }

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
    }
}
