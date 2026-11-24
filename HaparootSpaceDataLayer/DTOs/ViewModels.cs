using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Validation;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace HaparootSpaceDataLayer.DTOs
{
    internal static class Msg
    {
        public const string Required = "{0} را وارد کنید.";
        public const string MaxLength = "{0} حداکثر {1} کاراکتر است.";
        public const string Length = "{0} باید بین {2} تا {1} کاراکتر باشد.";
    }

    #region Account
    // Password login (admins / super admins).
    public class LoginViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [IranMobile]
        [Display(Name = "شماره موبایل")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [StringLength(100, ErrorMessage = Msg.MaxLength)]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "مرا به خاطر بسپار")]
        public bool RememberMe { get; set; }

        public string? ReturnUrl { get; set; }
    }
    public class RegisterViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "نام")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [IranMobile]
        [MaxLength(20)]
        [Display(Name = "شماره موبایل")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [StringLength(100, MinimumLength = 8, ErrorMessage = Msg.Length)]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "تکرار رمز عبور با رمز یکی نیست.")]
        [Display(Name = "تکرار رمز عبور")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // Step 1 of SMS login: ask for the phone number.
    public class OtpRequestViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [IranMobile]
        [MaxLength(20)]
        [Display(Name = "شماره موبایل")]
        public string PhoneNumber { get; set; } = string.Empty;

        // Honeypot: real users never see or fill this field; bots usually do.
        public string? Website { get; set; }

        public string? ReturnUrl { get; set; }
    }

    // Step 2 of SMS login: the 5-digit code (plus a name the first time).
    public class OtpVerifyViewModel
    {
        [Required]
        [IranMobile]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [RegularExpression(@"^\s*[0-9۰-۹٠-٩]{5}\s*$", ErrorMessage = "کد ۵ رقمی است.")]
        [Display(Name = "کد تایید")]
        public string Code { get; set; } = string.Empty;

        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "اسمت چیه؟")]
        public string? Name { get; set; }

        public bool IsNewUser { get; set; }

        public string? ReturnUrl { get; set; }
    }

    public class ProfileEditViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "نام")]
        public string Name { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "ایمیل معتبر نیست.")]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "ایمیل")]
        public string? Email { get; set; }

        [MaxLength(300, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "آدرس")]
        public string? Address { get; set; }

        [RegularExpression(@"^[0-9۰-۹]{10}$", ErrorMessage = "کد پستی ۱۰ رقمی است.")]
        [Display(Name = "کد پستی")]
        public string? PostalCode { get; set; }
    }
    #endregion

    #region Roles
    public class RoleEditViewModel
    {
        [Required]
        public int Id { get; set; }

        [Display(Name = "Role")]
        public RoleType Name { get; set; }

        [MaxLength(50)]
        [NoHtml]
        [Display(Name = "Display name")]
        public string? DisplayName { get; set; }
    }
    public class RoleViewModel
    {
        public int Id { get; set; }

        [Display(Name = "Role")]
        public RoleType Name { get; set; }

        [Display(Name = "Display name")]
        public string? DisplayName { get; set; }

        [Display(Name = "Users")]
        public int UsersCount { get; set; }

        // what the UI should show
        public string Title => string.IsNullOrWhiteSpace(DisplayName) ? Name.ToString() : DisplayName;
    }
    #endregion

    #region Shop & Cart
    public class ShopPageViewModel
    {
        public ProductGroupType Kind { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Subtitle { get; set; } = string.Empty;
        public string Accent { get; set; } = "orange";
        public string? Search { get; set; }
        public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    }

    public class CheckoutViewModel
    {
        [MaxLength(300, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "آدرس تحویل")]
        public string? DeliveryAddress { get; set; }

        [MaxLength(300, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "توضیحات سفارش")]
        public string? CustomerNote { get; set; }
    }

    public enum CartActionResult
    {
        Ok = 0,
        NotFound = 1,
        Unavailable = 2,
        OutOfStock = 3,
        Error = 4
    }
    #endregion

    #region Home
    public class CollabFormViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "اسم")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [IranMobile]
        [Display(Name = "شماره موبایل")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Display(Name = "چی کاره‌ای؟")]
        public CollabKind Kind { get; set; } = CollabKind.Baker;

        [Required(ErrorMessage = Msg.Required)]
        [StringLength(1000, MinimumLength = 10, ErrorMessage = Msg.Length)]
        [NoHtml]
        [Display(Name = "پیامت")]
        public string Message { get; set; } = string.Empty;

        // Honeypot field, see OtpRequestViewModel.
        public string? Website { get; set; }
    }

    public class HomePageViewModel
    {
        public IReadOnlyList<Product> CafePicks { get; set; } = Array.Empty<Product>();
        public IReadOnlyList<Product> BakeryPicks { get; set; } = Array.Empty<Product>();
        public IReadOnlyList<Product> AccessoryPicks { get; set; } = Array.Empty<Product>();
        public CollabFormViewModel Collab { get; set; } = new();
    }
    #endregion

    #region Admin
    public class ProductEditViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = Msg.Required)]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "نام محصول")]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "توضیحات")]
        public string? Description { get; set; }

        [Required(ErrorMessage = Msg.Required)]
        [Range(0, 1_000_000_000, ErrorMessage = "قیمت معتبر نیست.")]
        [Display(Name = "قیمت (تومان)")]
        public decimal Price { get; set; }

        [Range(0, 1_000_000_000, ErrorMessage = "قیمت معتبر نیست.")]
        [Display(Name = "قیمت دوم (اختیاری)")]
        public decimal? SecondaryPrice { get; set; }

        [Required]
        [Display(Name = "بخش")]
        public int ProductGroupId { get; set; }

        [Range(0, 100_000, ErrorMessage = "موجودی معتبر نیست.")]
        [Display(Name = "موجودی انبار")]
        public int StockQuantity { get; set; }

        [Display(Name = "قابل سفارش")]
        public bool IsAvailable { get; set; } = true;

        [Display(Name = "پیشنهاد ویژه صفحه اول")]
        public bool IsFeatured { get; set; }

        [MaxLength(40, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "تب منو (مثلاً نوشیدنی)")]
        public string? MenuSection { get; set; }

        [MaxLength(60, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "دسته منو (مثلاً بر پایه اسپرسو)")]
        public string? MenuCategory { get; set; }

        [Display(Name = "گرم")]
        public bool IsHot { get; set; }

        [Display(Name = "سرد")]
        public bool IsCold { get; set; }

        [Range(-10_000, 10_000)]
        [Display(Name = "ترتیب نمایش")]
        public int SortOrder { get; set; }

        [MaxLength(30, ErrorMessage = Msg.MaxLength)]
        [RegularExpression(@"^[A-Za-z0-9\-_]*$", ErrorMessage = "کد کالا فقط حروف انگلیسی، عدد و - است.")]
        [Display(Name = "کد کالا (SKU)")]
        public string? Sku { get; set; }

        public string? ImageUrl { get; set; }

        [Display(Name = "عکس محصول")]
        public IFormFile? Image { get; set; }

        [Display(Name = "حذف عکس فعلی")]
        public bool RemoveImage { get; set; }
    }

    public class StaffCreateViewModel
    {
        [Required(ErrorMessage = Msg.Required)]
        [MaxLength(100, ErrorMessage = Msg.MaxLength)]
        [NoHtml]
        [Display(Name = "نام")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [IranMobile]
        [Display(Name = "شماره موبایل")]
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [StringLength(100, MinimumLength = 10, ErrorMessage = Msg.Length)]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور")]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = Msg.Required)]
        [DataType(DataType.Password)]
        [Compare(nameof(Password), ErrorMessage = "تکرار رمز عبور با رمز یکی نیست.")]
        [Display(Name = "تکرار رمز عبور")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Display(Name = "نقش")]
        public RoleType Role { get; set; } = RoleType.Admin;
    }

    public class SetPasswordViewModel
    {
        [Required]
        public Guid UserId { get; set; }

        [Required(ErrorMessage = Msg.Required)]
        [StringLength(100, MinimumLength = 10, ErrorMessage = Msg.Length)]
        [DataType(DataType.Password)]
        [Display(Name = "رمز عبور جدید")]
        public string Password { get; set; } = string.Empty;
    }

    public class DashboardViewModel
    {
        public int ProductsCount { get; set; }
        public int OpenOrdersCount { get; set; }
        public int TodayOrdersCount { get; set; }
        public int UsersCount { get; set; }
        public int UnreadCollabCount { get; set; }
        public decimal TodayRevenue { get; set; }
        public IReadOnlyList<Order> LatestOrders { get; set; } = Array.Empty<Order>();
    }
    #endregion

    #region Menu (Blazor)
    public record MenuCategoryDto(string Name, IReadOnlyList<Product> Items);
    public record MenuSectionDto(string Name, IReadOnlyList<MenuCategoryDto> Categories);
    #endregion
}
