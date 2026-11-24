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
    public class RoleServices : IRole
    {
        private readonly HaparotContext _context;
        private readonly ILogger<RoleServices> _logger;

        public RoleServices(HaparotContext context, ILogger<RoleServices> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<bool> CreateRole(Role role)
        {
            try
            {
                _context.Roles.Add(role);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Role.");
                return false;
            }
        }

        public async Task<Role?> GetRoleById(int id)
        {
            try
            {
                return await _context.Roles.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Role {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<Role>> GetRoles()
        {
            try
            {
                var items = await _context.Roles.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Roles successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Roles.");
                return Enumerable.Empty<Role>();
            }
        }

        public async Task<bool> EditRole(Role role)
        {
            try
            {
                _context.Roles.Update(role);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit Role {Id}.", role.Id);
                return false;
            }
        }

        public async Task<bool> DeleteRole(int id)
        {
            try
            {
                var role = await _context.Roles.FirstOrDefaultAsync(x => x.Id == id);
                if (role is null)
                {
                    _logger.LogWarning("Role {Id} not found for delete.", id);
                    return false;
                }

                role.IsDeleted = true; 
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Role {Id}.", id);
                return false;
            }
        }
        public async Task<Role?> GetRoleByName(string name)
        {
            try
            {
                // Compare as enum values so the query translates on every database provider.
                if (!Enum.TryParse<RoleType>(name, ignoreCase: true, out var roleType))
                    return null;
                return await _context.Roles.FirstOrDefaultAsync(x => x.Name == roleType);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get Role by name {Name}.", name);
                return null;
            }
        }
    }
}
