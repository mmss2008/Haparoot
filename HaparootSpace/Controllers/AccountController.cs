using HaparootSpace.Infrastructure;
using HaparootSpace.Models;
using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace HaparootSpace.Controllers
{
    public class AccountController : Controller
    {
        private const string PhoneKey = "otp_phone";
        private const string WaitKey = "otp_wait";
        private const string ReturnKey = "otp_return";

        private readonly IUser _users;
        private readonly IRole _roles;
        private readonly IOtp _otp;
        private readonly IOrder _orders;
        private readonly ILogger<AccountController> _logger;

        public AccountController(IUser users, IRole roles, IOtp otp, IOrder orders, ILogger<AccountController> logger)
        {
            _users = users;
            _roles = roles;
            _otp = otp;
            _orders = orders;
            _logger = logger;
        }

        private string SafeReturn(string? returnUrl, string fallback) =>
            !string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : fallback;

        #region SMS login (customers)
        [HttpGet("login")]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return Redirect(SafeReturn(returnUrl, "/me"));
            return View(new OtpRequestViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost("login")]
        [EnableRateLimiting(RateLimits.Otp)]
        public async Task<IActionResult> Login(OtpRequestViewModel model)
        {
            if (!string.IsNullOrEmpty(model.Website))
                return RedirectToAction(nameof(Login)); // honeypot: bot

            if (!ModelState.IsValid)
                return View(model);

            var phone = PersianText.NormalizePhone(model.PhoneNumber);
            var result = await _otp.SendCode(phone, HttpContext.ClientIp());
            switch (result.Status)
            {
                case OtpSendStatus.Sent:
                case OtpSendStatus.TooSoon:
                    TempData[PhoneKey] = phone;
                    TempData[WaitKey] = result.WaitSeconds;
                    TempData[ReturnKey] = SafeReturn(model.ReturnUrl, "");
                    return RedirectToAction(nameof(Verify));
                case OtpSendStatus.TooManyRequests:
                    ModelState.AddModelError("", "تعداد درخواست کد زیاد شد. یک ساعت دیگه دوباره امتحان کن.");
                    break;
                case OtpSendStatus.SmsFailed:
                    ModelState.AddModelError("", "ارسال پیامک انجام نشد. کمی بعد دوباره امتحان کن.");
                    break;
                default:
                    ModelState.AddModelError("", "یه مشکلی پیش اومد، دوباره امتحان کن.");
                    break;
            }
            return View(model);
        }

        [HttpGet("login/verify")]
        public async Task<IActionResult> Verify()
        {
            if (TempData.Peek(PhoneKey) is not string phone)
                return RedirectToAction(nameof(Login));

            ViewBag.Wait = TempData[WaitKey] as int? ?? 0;
            return View(new OtpVerifyViewModel
            {
                PhoneNumber = phone,
                IsNewUser = !await _users.PhoneExists(phone),
                ReturnUrl = TempData.Peek(ReturnKey) as string
            });
        }

        [HttpPost("login/verify")]
        [EnableRateLimiting(RateLimits.Auth)]
        public async Task<IActionResult> Verify(OtpVerifyViewModel model)
        {
            // The phone comes from the server-side TempData, never from the form.
            if (TempData.Peek(PhoneKey) is not string phone)
                return RedirectToAction(nameof(Login));
            model.PhoneNumber = phone;
            ModelState.Remove(nameof(model.PhoneNumber));

            if (!ModelState.IsValid)
                return View(model);

            var status = await _otp.VerifyCode(phone, model.Code);
            if (status != OtpVerifyStatus.Success)
            {
                var message = status switch
                {
                    OtpVerifyStatus.Expired => "کد منقضی شده؛ یه کد جدید بگیر.",
                    OtpVerifyStatus.TooManyAttempts => "تعداد تلاش زیاد شد؛ یه کد جدید بگیر.",
                    _ => "کد درست نیست."
                };
                ModelState.AddModelError(nameof(model.Code), message);
                model.Code = string.Empty;
                return View(model);
            }

            var user = await _users.GetOrCreateCustomer(phone, model.Name);
            if (user is null)
            {
                ModelState.AddModelError("", "این حساب غیرفعال است. با هپروت تماس بگیر.");
                return View(model);
            }

            // Staff accounts must use their password (staff login), not just an SMS code.
            if (user.Role.Name != RoleType.RegularUser)
            {
                TempData.Remove(PhoneKey);
                TempData["info"] = "این حساب مخصوص کارکنان است؛ از «ورود کارکنان» وارد شو.";
                return RedirectToAction(nameof(StaffLogin));
            }

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, user.ToPrincipal(),
                new AuthenticationProperties { IsPersistent = true, ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30), AllowRefresh = true });

            var returnUrl = TempData[ReturnKey] as string;
            TempData.Remove(PhoneKey);
            TempData.Remove(WaitKey);
            TempData["ok"] = $"خوش اومدی {user.Name}! 🌼";
            return Redirect(SafeReturn(returnUrl ?? model.ReturnUrl, "/me"));
        }

        [HttpPost("login/resend")]
        [EnableRateLimiting(RateLimits.Otp)]
        public async Task<IActionResult> Resend()
        {
            if (TempData.Peek(PhoneKey) is not string phone)
                return RedirectToAction(nameof(Login));

            var result = await _otp.SendCode(phone, HttpContext.ClientIp());
            TempData[WaitKey] = result.WaitSeconds;
            TempData[result.Status == OtpSendStatus.Sent ? "ok" : "err"] = result.Status switch
            {
                OtpSendStatus.Sent => "کد جدید فرستاده شد.",
                OtpSendStatus.TooSoon => "چند ثانیه صبر کن و دوباره امتحان کن.",
                OtpSendStatus.TooManyRequests => "تعداد درخواست کد زیاد شد. یک ساعت دیگه امتحان کن.",
                _ => "ارسال پیامک انجام نشد."
            };
            return RedirectToAction(nameof(Verify));
        }
        #endregion

        #region Password login (staff)
        [HttpGet("staff/login")]
        public IActionResult StaffLogin(string? returnUrl = null)
        {
            if (User.IsStaff())
                return Redirect(SafeReturn(returnUrl, "/admin"));
            return View(new LoginViewModel { ReturnUrl = returnUrl });
        }

        [HttpPost("staff/login")]
        [EnableRateLimiting(RateLimits.Auth)]
        public async Task<IActionResult> StaffLogin(LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var result = await _users.PasswordLogin(model.PhoneNumber, model.Password);
            model.Password = string.Empty;

            switch (result.Status)
            {
                case PasswordLoginStatus.Success when result.User is not null:
                    var persistent = model.RememberMe;
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, result.User.ToPrincipal(),
                        new AuthenticationProperties
                        {
                            IsPersistent = persistent,
                            ExpiresUtc = DateTimeOffset.UtcNow.Add(persistent ? TimeSpan.FromDays(7) : TimeSpan.FromHours(12)),
                            AllowRefresh = true
                        });
                    _logger.LogInformation("Staff user {Id} signed in.", result.User.Id);
                    var home = result.User.Role.Name == RoleType.SuperAdmin ? "/superadmin" : "/admin";
                    return Redirect(SafeReturn(model.ReturnUrl, home));

                case PasswordLoginStatus.LockedOut:
                    var minutes = Math.Max(1, (int)Math.Ceiling(((result.LockedUntilUtc ?? DateTime.UtcNow) - DateTime.UtcNow).TotalMinutes));
                    ModelState.AddModelError("", $"به خاطر تلاش‌های ناموفق، حساب برای {PersianText.ToPersianDigits(minutes)} دقیقه قفل شد.");
                    break;

                case PasswordLoginStatus.Error:
                    ModelState.AddModelError("", "یه مشکلی پیش اومد، دوباره امتحان کن.");
                    break;

                default:
                    ModelState.AddModelError("", "شماره یا رمز عبور درست نیست.");
                    break;
            }
            return View(model);
        }
        #endregion

        [HttpPost("logout")]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            TempData["ok"] = "از حسابت خارج شدی. زود برگرد! 👋";
            return Redirect("/");
        }

        [HttpGet("denied")]
        public IActionResult Denied() => View();

        #region User page
        [Authorize]
        [HttpGet("me")]
        public async Task<IActionResult> Profile()
        {
            var id = User.GetUserId()!.Value;
            var user = await _users.GetActiveUserWithRole(id);
            if (user is null)
                return Challenge();

            var orders = (await _orders.GetOrdersByUser(id)).ToList();
            return View(new ProfilePageViewModel
            {
                User = user,
                Orders = orders,
                Edit = new ProfileEditViewModel { Name = user.Name, Email = user.Email, Address = user.Address, PostalCode = user.PostalCode }
            });
        }

        [Authorize]
        [HttpPost("me")]
        public async Task<IActionResult> Profile([Bind(Prefix = "Edit")] ProfileEditViewModel model)
        {
            var id = User.GetUserId()!.Value;
            if (!ModelState.IsValid)
            {
                var user = await _users.GetActiveUserWithRole(id);
                if (user is null)
                    return Challenge();
                ViewBag.OpenTab = "panel-info";
                return View(new ProfilePageViewModel
                {
                    User = user,
                    Orders = (await _orders.GetOrdersByUser(id)).ToList(),
                    Edit = model
                });
            }

            if (await _users.UpdateProfile(id, model))
            {
                // Re-issue the login cookie so the new name shows up right away (header, panels).
                var fresh = await _users.GetActiveUserWithRole(id);
                if (fresh is not null)
                {
                    var current = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, fresh.ToPrincipal(),
                        current.Properties ?? new AuthenticationProperties());
                }
                TempData["ok"] = "اطلاعات ذخیره شد ✔";
            }
            else
                TempData["err"] = "ذخیره انجام نشد، دوباره امتحان کن.";
            return RedirectToAction(nameof(Profile));
        }

        [Authorize]
        [HttpGet("me/orders/{id:int}")]
        public async Task<IActionResult> Order(int id)
        {
            var order = await _orders.GetOrderForUser(User.GetUserId()!.Value, id);
            if (order is null)
                return NotFound();
            return View(order);
        }
        #endregion
    }
}
