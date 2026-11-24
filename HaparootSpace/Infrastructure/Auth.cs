using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;

namespace HaparootSpace.Infrastructure
{
    public static class Roles
    {
        public const string User = nameof(RoleType.RegularUser);
        public const string Admin = nameof(RoleType.Admin);
        public const string SuperAdmin = nameof(RoleType.SuperAdmin);
    }

    public static class Policies
    {
        public const string Staff = "Staff";           // Admin or SuperAdmin
        public const string SuperAdmin = "SuperAdmin";
    }

    public static class ClaimsExtensions
    {
        public const string StampClaim = "haparoot:stamp";

        public static Guid? GetUserId(this ClaimsPrincipal user) =>
            Guid.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

        public static bool IsStaff(this ClaimsPrincipal user) =>
            user.IsInRole(Roles.Admin) || user.IsInRole(Roles.SuperAdmin);

        public static ClaimsPrincipal ToPrincipal(this User user)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new(ClaimTypes.Name, user.Name),
                new(ClaimTypes.MobilePhone, user.PhoneNumber),
                new(ClaimTypes.Role, user.Role.Name.ToString()),
                new(StampClaim, user.SecurityStamp)
            };
            return new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme));
        }
    }

    // Runs on each authenticated request: the cookie is rejected once the user is disabled,
    // their role changes or their password is reset (the security stamp changes).
    public static class AuthCookieValidator
    {
        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            var id = context.Principal?.GetUserId();
            var stamp = context.Principal?.FindFirstValue(ClaimsExtensions.StampClaim);
            if (id is null || stamp is null)
            {
                await Reject(context);
                return;
            }

            var users = context.HttpContext.RequestServices.GetRequiredService<IUser>();
            var user = await users.GetActiveUserWithRole(id.Value);
            if (user is null || user.SecurityStamp != stamp)
                await Reject(context);
        }

        private static async Task Reject(CookieValidatePrincipalContext context)
        {
            context.RejectPrincipal();
            await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        }
    }
}
