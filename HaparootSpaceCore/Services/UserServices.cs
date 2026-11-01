using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceCore.Services
{
    public class UserServices : IUser
    {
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
        private static string NormalizePhone(string phone)
        {
            var sb = new StringBuilder();
            foreach (var c in phone.Trim())
            {
                if (char.IsDigit(c))
                    sb.Append((int)char.GetNumericValue(c));
                else if (c == '+' && sb.Length == 0)
                    sb.Append(c);
            }
            return sb.ToString();
        }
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

                user.PasswordHash = _passwordHasher.HashPassword(user, password);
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
            try
            {
                var user = await GetUserByPhone(phoneNumber);
                if (user is null)
                    return null;

                var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
                if (result == PasswordVerificationResult.Failed)
                    return null;

                if (result == PasswordVerificationResult.SuccessRehashNeeded)
                    user.PasswordHash = _passwordHasher.HashPassword(user, password);

                user.LastLoginAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                return user;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to validate credentials.");
                return null;
            }
        }
        #endregion
    }
}
