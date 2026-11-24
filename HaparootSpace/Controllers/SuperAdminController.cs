using HaparootSpace.Infrastructure;
using HaparootSpace.Models;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HaparootSpace.Controllers
{
    // Super admin page: people and permissions. (Super admins can also use everything under /admin.)
    [Authorize(Policy = Policies.SuperAdmin)]
    [Route("superadmin")]
    public class SuperAdminController : Controller
    {
        private readonly IUser _users;
        private readonly ILogger<SuperAdminController> _logger;

        public SuperAdminController(IUser users, ILogger<SuperAdminController> logger)
        {
            _users = users;
            _logger = logger;
        }

        private Guid Me => User.GetUserId()!.Value;

        [HttpGet("")]
        public async Task<IActionResult> Index(string? q) => View(new SuperAdminUsersViewModel
        {
            Search = q,
            Users = (await _users.GetUsersForAdmin(q)).ToList(),
            CurrentUserId = Me
        });

        [HttpPost("users/{id:guid}/role")]
        public async Task<IActionResult> SetRole(Guid id, RoleType role)
        {
            if (id == Me)
                TempData["err"] = "نقش خودت را از اینجا نمی‌توانی عوض کنی.";
            else if (await _users.SetRole(id, role))
            {
                _logger.LogWarning("User {Target} role set to {Role} by {Admin}.", id, role, Me);
                TempData["ok"] = $"نقش جدید: {UiText.Role(role)}";
            }
            else
                TempData["err"] = "تغییر نقش انجام نشد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("users/{id:guid}/active")]
        public async Task<IActionResult> SetActive(Guid id, bool active)
        {
            if (id == Me)
                TempData["err"] = "حساب خودت را نمی‌توانی غیرفعال کنی.";
            else if (await _users.SetActive(id, active))
            {
                _logger.LogWarning("User {Target} active={Active} by {Admin}.", id, active, Me);
                TempData["ok"] = active ? "حساب فعال شد." : "حساب غیرفعال شد و از همه دستگاه‌ها خارج شد.";
            }
            else
                TempData["err"] = "انجام نشد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet("staff/new")]
        public IActionResult NewStaff() => View(new StaffCreateViewModel());

        [HttpPost("staff/new")]
        public async Task<IActionResult> NewStaff(StaffCreateViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var error = await _users.CreateStaff(model);
            if (error is not null)
            {
                ModelState.AddModelError("", error);
                model.Password = model.ConfirmPassword = string.Empty;
                return View(model);
            }

            _logger.LogWarning("Staff account ({Role}) created by {Admin}.", model.Role, Me);
            TempData["ok"] = $"حساب {UiText.Role(model.Role)} برای «{model.Name}» ساخته شد.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost("users/password")]
        public async Task<IActionResult> SetPassword(SetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
                TempData["err"] = ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault();
            else if (await _users.SetPassword(model.UserId, model.Password))
            {
                _logger.LogWarning("Password of {Target} reset by {Admin}.", model.UserId, Me);
                TempData["ok"] = "رمز عبور عوض شد.";
            }
            else
                TempData["err"] = "تغییر رمز انجام نشد.";
            return RedirectToAction(nameof(Index));
        }
    }
}
