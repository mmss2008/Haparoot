using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class UserServices : IUser
    {
        public const int MaxFailedLogins = 5;
        public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

        private readonly HaparotContext _context;
        private readonly ILogger<UserServices> _logger;
        private readonly IPasswordHasher<User> _passwordHasher;

        public UserServices(HaparotContext context, ILogger<UserServices> logger, IPasswordHasher<User> passwordHasher)
        {
            _context = context;
            _logger = logger;
            _passwordHasher = passwordHasher;
        }
        #region CRUDservices
        public async Task<bool> CreateUser(User user)
        {
            try
            {
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create User.");
                return false;
            }
        }

        public async Task<User?> GetUserById(Guid id)
        {
            try
            {
                return await _context.Users.FirstOrDefaultAsync(x => x.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get User {Id}.", id);
                return null;
            }
        }

        public async Task<IEnumerable<User>> GetUsers()
        {
            try
            {
                var items = await _context.Users.AsNoTracking().ToListAsync();
                _logger.LogInformation("Retrieved {Count} Users successfully.", items.Count);
                return items;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to retrieve Users.");
                return Enumerable.Empty<User>();
            }
        }

        public async Task<bool> EditUser(User user)
        {
            try
            {
                _context.Users.Update(user);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to edit User {Id}.", user.Id);
                return false;
            }
        }

        public async Task<bool> DeleteUser(Guid id)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == id);
                if (user is null)
                {
                    _logger.LogWarning("User {Id} not found for delete.", id);
                    return false;
                }

                user.IsActive = false;
                user.SecurityStamp = NewStamp();
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete User {Id}.", id);
                return false;
            }
        }
        #endregion
        #region Auth
        private static string NormalizePhone(string phone) => PersianText.NormalizePhone(phone);

        private static string NewStamp() => Guid.NewGuid().ToString("N");

        private static string NewInviteCode()
        {
            const string alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";
            return string.Create(4, 0, (span, _) =>
            {
                for (var i = 0; i < span.Length; i++)
                    span[i] = alphabet[RandomNumberGenerator.GetInt32(alphabet.Length)];
            });
        }

        // Customers who sign in by SMS get a long random password nobody knows.
        private static string UnusablePassword() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        public async Task<User?> GetUserByPhone(string phoneNumber)
        {
            try
            {
                var phone = NormalizePhone(phoneNumber);
                return await _context.Users
                    .Include(x => x.Role)
                    .FirstOrDefaultAsync(x => x.PhoneNumber == phone);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to get User by phone.");
                return null;
            }
        }
        public async Task<bool> PhoneExists(string phoneNumber)
        {
            try
            {
                var phone = NormalizePhone(phoneNumber);
                return await _context.Users.IgnoreQueryFilters().AnyAsync(x => x.PhoneNumber == phone);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to check phone.");
                return true; // fail safe: treat as taken
            }
        }
        public async Task<bool> RegisterUser(User user, string password)
        {
            try
            {
                user.PhoneNumber = NormalizePhone(user.PhoneNumber);

                if (await PhoneExists(user.PhoneNumber))
                {
                    _logger.LogWarning("Registration rejected: phone already exists.");
                    return false;
                }

                if (user.Id == Guid.Empty)
                    user.Id = Guid.NewGuid();
                if (string.IsNullOrEmpty(user.InviteCode))
                    user.InviteCode = NewInviteCode();
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                user.SecurityStamp = NewStamp();
                user.IsActive = true;
                user.CreatedAt = DateTime.UtcNow;

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to register User.");
                return false;
            }
        }
        public async Task<User?> ValidateCredentials(string phoneNumber, string password)
        {
            var result = await PasswordLogin(phoneNumber, password);
            return result.Status == PasswordLoginStatus.Success ? result.User : null;
        }

        public async Task<PasswordLoginResult> PasswordLogin(string phoneNumber, string password)
        {
            try
            {
                var user = await GetUserByPhone(phoneNumber);
                if (user is null)
                {
                    // Hash anyway so "unknown phone" and "wrong password" take the same time.
                    _passwordHasher.HashPassword(new User(), password);
                    return new PasswordLoginResult(PasswordLoginStatus.InvalidCredentials);
                }

                if (user.LockoutEndUtc is { } until && until > DateTime.UtcNow)
                    return new PasswordLoginResult(PasswordLoginStatus.LockedOut, LockedUntilUtc: until);

                var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
                if (result == PasswordVerificationResult.Failed)
                {
                    user.FailedLoginCount++;
                    if (user.FailedLoginCount >= MaxFailedLogins)
                    {
                        user.LockoutEndUtc = DateTime.UtcNow.Add(LockoutDuration);
                        user.FailedLoginCount = 0;
                        _logger.LogWarning("User {Id} locked out after repeated failed logins.", user.Id);
                    }
                    await _context.SaveChangesAsync();
                    return new PasswordLoginResult(PasswordLoginStatus.InvalidCredentials);
                }

                // Password login is only for staff; customers use SMS codes.
                // Same answer as a wrong password so the form does not reveal who is staff.
                if (user.Role.Name == RoleType.RegularUser)
                    return new PasswordLoginResult(PasswordLoginStatus.InvalidCredentials);

                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                    user.PasswordHash = _passwordHasher.HashPassword(user, password);

                user.FailedLoginCount = 0;
                user.LockoutEndUtc = null;
                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return new PasswordLoginResult(PasswordLoginStatus.Success, user);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to validate credentials.");
                return new PasswordLoginResult(PasswordLoginStatus.Error);
            }
        }

        public async Task<User?> GetOrCreateCustomer(string phoneNumber, string? name)
        {
            try
            {
                var phone = NormalizePhone(phoneNumber);
                if (!PersianText.IsIranMobile(phone))
                    return null;

                var user = await GetUserByPhone(phone);
                if (user is not null)
                {
                    user.LastLoginAt = DateTime.UtcNow;
                    await _context.SaveChangesAsync();
                    return user;
                }

                // Exists but disabled: do not silently create a second account.
                if (await PhoneExists(phone))
                    return null;

                user = new User
                {
                    Id = Guid.NewGuid(),
                    Name = string.IsNullOrWhiteSpace(name) ? "دوست هپروتی" : name.Trim(),
                    PhoneNumber = phone,
                    RoleId = RoleIds.RegularUser,
                    InviteCode = NewInviteCode(),
                    SecurityStamp = NewStamp(),
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginAt = DateTime.UtcNow
                };
                user.PasswordHash = _passwordHasher.HashPassword(user, UnusablePassword());

                _context.Users.Add(user);
                await _context.SaveChangesAsync();
                await _context.Entry(user).Reference(u => u.Role).LoadAsync();
                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to sign in customer by phone.");
                return null;
            }
        }

        public async Task<User?> GetActiveUserWithRole(Guid id)
        {
            try
            {
                return await _context.Users.AsNoTracking().Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == id);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load User {Id} with role.", id);
                return null;
            }
        }
        #endregion
        #region Profile
        public async Task<bool> UpdateProfile(Guid id, ProfileEditViewModel model)
        {
            try
            {
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Id == id);
                if (user is null)
                    return false;

                user.Name = model.Name.Trim();
                user.Email = string.IsNullOrWhiteSpace(model.Email) ? null : model.Email.Trim();
                user.Address = string.IsNullOrWhiteSpace(model.Address) ? null : model.Address.Trim();
                user.PostalCode = string.IsNullOrWhiteSpace(model.PostalCode) ? null : PersianText.NormalizeDigits(model.PostalCode);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update profile of User {Id}.", id);
                return false;
            }
        }
        #endregion
        #region SuperAdmin
        public async Task<IEnumerable<User>> GetUsersForAdmin(string? search, int take = 300)
        {
            try
            {
                // IgnoreQueryFilters so disabled users stay visible and can be re-enabled.
                var query = _context.Users.AsNoTracking().IgnoreQueryFilters().Include(u => u.Role).AsQueryable();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    var s = search.Trim();
                    if (s.Length > 50) s = s[..50];
                    var phone = NormalizePhone(s);
                    query = query.Where(u => u.Name.Contains(s) || (phone.Length > 0 && u.PhoneNumber.Contains(phone)));
                }
                return await query
                    .OrderByDescending(u => u.RoleId).ThenByDescending(u => u.CreatedAt)
                    .Take(Math.Clamp(take, 1, 1000))
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to load users for admin.");
                return Enumerable.Empty<User>();
            }
        }

        private async Task<bool> IsLastSuperAdmin(User user)
        {
            if (user.RoleId != RoleIds.SuperAdmin)
                return false;
            var others = await _context.Users.CountAsync(u => u.RoleId == RoleIds.SuperAdmin && u.Id != user.Id);
            return others == 0;
        }

        public async Task<bool> SetRole(Guid id, RoleType role)
        {
            try
            {
                if (!Enum.IsDefined(role))
                    return false;

                var user = await _context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
                if (user is null)
                    return false;

                var roleId = role switch
                {
                    RoleType.SuperAdmin => RoleIds.SuperAdmin,
                    RoleType.Admin => RoleIds.Admin,
                    _ => RoleIds.RegularUser
                };
                if (user.RoleId == roleId)
                    return true;
                if (roleId != RoleIds.SuperAdmin && await IsLastSuperAdmin(user))
                    return false; // never leave the site without a super admin

                user.RoleId = roleId;
                user.SecurityStamp = NewStamp(); // forces the user to sign in again with the new role
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change role of User {Id}.", id);
                return false;
            }
        }

        public async Task<bool> SetActive(Guid id, bool active)
        {
            try
            {
                var user = await _context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
                if (user is null)
                    return false;
                if (!active && await IsLastSuperAdmin(user))
                    return false;

                user.IsActive = active;
                user.SecurityStamp = NewStamp();
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to change active flag of User {Id}.", id);
                return false;
            }
        }

        public async Task<bool> SetPassword(Guid id, string password)
        {
            try
            {
                var user = await _context.Users.IgnoreQueryFilters().FirstOrDefaultAsync(u => u.Id == id);
                if (user is null)
                    return false;

                user.PasswordHash = _passwordHasher.HashPassword(user, password);
                user.SecurityStamp = NewStamp();
                user.FailedLoginCount = 0;
                user.LockoutEndUtc = null;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to set password of User {Id}.", id);
                return false;
            }
        }

        public async Task<string?> CreateStaff(StaffCreateViewModel model)
        {
            try
            {
                if (model.Role is not (RoleType.Admin or RoleType.SuperAdmin))
                    return "نقش انتخاب‌شده معتبر نیست.";

                if (await PhoneExists(model.PhoneNumber))
                    return "این شماره قبلاً ثبت شده؛ نقشش را از فهرست کاربران عوض کنید.";

                var user = new User
                {
                    Name = model.Name.Trim(),
                    PhoneNumber = model.PhoneNumber,
                    RoleId = model.Role == RoleType.SuperAdmin ? RoleIds.SuperAdmin : RoleIds.Admin
                };
                return await RegisterUser(user, model.Password) ? null : "ساخت کاربر انجام نشد.";
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create staff user.");
                return "ساخت کاربر انجام نشد.";
            }
        }
        #endregion
    }
}
