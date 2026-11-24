using HaparootSpaceDataLayer.DTOs;
using HaparootSpaceDataLayer.Entities;

namespace HaparootSpace.Models
{
    public class ProfilePageViewModel
    {
        public const int StampsPerReward = 8;

        public User User { get; set; } = null!;
        public IReadOnlyList<Order> Orders { get; set; } = Array.Empty<Order>();
        public ProfileEditViewModel Edit { get; set; } = new();

        public int CompletedOrders => Orders.Count(o => o.Status == OrderStatus.Completed);
        // Coffee card: every 8 completed orders earns a free coffee.
        public int Stamps => CompletedOrders % StampsPerReward;
        public int Points => (int)(Orders.Where(o => o.Status == OrderStatus.Completed).Sum(o => o.TotalPrice) / 10_000m);
    }

    public class AdminProductsViewModel
    {
        public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
        public int? GroupId { get; set; }
        public string? Search { get; set; }
    }

    public class AdminOrdersViewModel
    {
        public IReadOnlyList<Order> Orders { get; set; } = Array.Empty<Order>();
        public OrderStatus? Status { get; set; }
    }

    public class ProductFormPageViewModel
    {
        public ProductEditViewModel Form { get; set; } = new();
        public IReadOnlyList<ProductGroup> Groups { get; set; } = Array.Empty<ProductGroup>();
        public IReadOnlyList<string> Sections { get; set; } = Array.Empty<string>();
        public IReadOnlyList<string> Categories { get; set; } = Array.Empty<string>();
        public bool IsNew => Form.Id == 0;
    }

    public class SuperAdminUsersViewModel
    {
        public IReadOnlyList<User> Users { get; set; } = Array.Empty<User>();
        public string? Search { get; set; }
        public Guid CurrentUserId { get; set; }
    }

    public static class UiText
    {
        public static string Status(OrderStatus status) => status switch
        {
            OrderStatus.PendingPayment => "در انتظار پرداخت",
            OrderStatus.Paid => "پرداخت شد",
            OrderStatus.Preparing => "در حال آماده‌سازی",
            OrderStatus.Ready => "آماده تحویل",
            OrderStatus.Completed => "تحویل شد",
            OrderStatus.Cancelled => "لغو شد",
            _ => status.ToString()
        };

        public static string Role(RoleType role) => role switch
        {
            RoleType.SuperAdmin => "سوپرادمین",
            RoleType.Admin => "ادمین",
            _ => "کاربر"
        };

        public static string Collab(CollabKind kind) => kind switch
        {
            CollabKind.Baker => "شیرینی‌پز",
            CollabKind.Artist => "هنرمند",
            CollabKind.Brand => "برند",
            _ => "سایر"
        };

        public static string GroupCss(int groupId) => groupId switch
        {
            HaparootSpaceDataLayer.Context.ProductGroupIds.Bakery => "bakery",
            HaparootSpaceDataLayer.Context.ProductGroupIds.Accessory => "accessory",
            _ => "cafe"
        };

        public static string GroupName(int groupId) => groupId switch
        {
            HaparootSpaceDataLayer.Context.ProductGroupIds.Bakery => "خوردنی فروشی",
            HaparootSpaceDataLayer.Context.ProductGroupIds.Accessory => "خنزر پنزر فروشی",
            _ => "کافه"
        };

        // Placeholder art for products without a photo.
        public static string FallbackImage(int groupId) => groupId switch
        {
            HaparootSpaceDataLayer.Context.ProductGroupIds.Bakery => "/img/sticker-yellow-1.webp",
            HaparootSpaceDataLayer.Context.ProductGroupIds.Accessory => "/img/sticker-green.webp",
            _ => "/img/mascot-smile.webp"
        };
    }
}

namespace HaparootSpace.Models
{
    public record PageHeroModel(string Title, string? Subtitle = null, string Color = "");
}
