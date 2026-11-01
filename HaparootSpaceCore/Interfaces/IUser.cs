using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public interface IUser
    {
        #region CRUDServices
        Task<bool> CreateUser(User user);
        Task<User?> GetUserById(Guid id);
        Task<IEnumerable<User>> GetUsers();
        Task<bool> EditUser(User user);
        Task<bool> DeleteUser(Guid id);
        #endregion

        #region Auth
        Task<User?> GetUserByPhone(string phoneNumber);
        Task<bool> PhoneExists(string phoneNumber);
        Task<bool> RegisterUser(User user, string password);
        Task<User?> ValidateCredentials(string phoneNumber, string password);
        #endregion
    }
}