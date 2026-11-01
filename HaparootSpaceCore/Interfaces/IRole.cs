using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IRole
    {
        #region CRUDServices
        Task<bool> CreateRole(Role role);
        Task<Role?> GetRoleById(int id);
        Task<IEnumerable<Role>> GetRoles();
        Task<bool> EditRole(Role role);
        Task<bool> DeleteRole(int id);
        Task<Role?> GetRoleByName(string name);
        #endregion
    }
}
