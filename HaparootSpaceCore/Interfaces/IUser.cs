using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Interfaces
{
    public enum PasswordLoginStatus
    {
        Success = 0,
        InvalidCredentials = 1,
        LockedOut = 2,
        NotStaff = 3,
        Error = 4
    }

    public record PasswordLoginResult(PasswordLoginStatus Status, User? User = null, DateTime? LockedUntilUtc = null);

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

        // Password login for staff, with lockout after repeated failures.
        Task<PasswordLoginResult> PasswordLogin(string phoneNumber, string password);
        // SMS login: returns the existing customer or creates a new one.
        Task<User?> GetOrCreateCustomer(string phoneNumber, string? name);
        // Used on every request to make sure a login cookie is still valid.
        Task<User?> GetActiveUserWithRole(Guid id);
        #endregion

        #region Profile
        Task<bool> UpdateProfile(Guid id, ProfileEditViewModel model);
        #endregion

        #region SuperAdmin
        Task<IEnumerable<User>> GetUsersForAdmin(string? search, int take = 300);
        Task<bool> SetRole(Guid id, RoleType role);
        Task<bool> SetActive(Guid id, bool active);
        Task<bool> SetPassword(Guid id, string password);
        Task<string?> CreateStaff(StaffCreateViewModel model); // returns an error message, or null on success
        #endregion
    }
}
