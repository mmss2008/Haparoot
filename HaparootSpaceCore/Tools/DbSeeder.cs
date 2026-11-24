using HaparootSpaceCore.Interfaces;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using HaparootSpaceDataLayer.Tools;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace HaparootSpaceCore.Tools
{
    // Creates/updates the database and fills in the data the site needs to work on day one.
    public static class DbSeeder
    {
        public static async Task InitializeAsync(IServiceProvider services, bool seed)
        {
            using var scope = services.CreateScope();
            var sp = scope.ServiceProvider;
            var config = sp.GetRequiredService<IConfiguration>();
            var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger("HaparootSpace.DbSeeder");
            var context = sp.GetRequiredService<HaparotContext>();

            if (ServiceRegistration.UsesSqlite(config))
                await context.Database.EnsureCreatedAsync();
            else if (config.GetValue("Database:MigrateOnStartup", true))
                await context.Database.MigrateAsync();

            if (!seed)
                return;

            await SeedCafeMenu(context, logger);
            await SeedSuperAdmin(sp.GetRequiredService<IUser>(), context, config, logger);
            if (config.GetValue("Seed:DemoShopProducts", false))
                await SeedDemoShop(context, logger);
        }

        private static async Task SeedSuperAdmin(IUser users, HaparotContext context, IConfiguration config, ILogger logger)
        {
            if (await context.Users.IgnoreQueryFilters().AnyAsync(u => u.RoleId == RoleIds.SuperAdmin))
                return;

            // Never hard-coded: set these with user-secrets / environment variables, then remove them.
            var phone = config["Seed:SuperAdmin:Phone"];
            var password = config["Seed:SuperAdmin:Password"];
            if (string.IsNullOrWhiteSpace(phone) || string.IsNullOrWhiteSpace(password))
            {
                logger.LogWarning("No super admin exists yet. Set Seed:SuperAdmin:Phone and Seed:SuperAdmin:Password to create one.");
                return;
            }
            if (!PersianText.IsIranMobile(phone) || password.Length < 10)
            {
                logger.LogError("Seed:SuperAdmin needs a valid Iranian mobile number and a password of at least 10 characters.");
                return;
            }

            var ok = await users.RegisterUser(new User
            {
                Name = config["Seed:SuperAdmin:Name"] ?? "مدیر هپروت",
                PhoneNumber = phone,
                RoleId = RoleIds.SuperAdmin
            }, password);
            logger.LogInformation(ok ? "Super admin account created." : "Super admin account could not be created.");
        }

        private static async Task SeedCafeMenu(HaparotContext context, ILogger logger)
        {
            if (await context.Products.IgnoreQueryFilters().AnyAsync(p => p.ProductGroupId == ProductGroupIds.Cafe))
                return;

            var order = 0;
            var products = new List<Product>();
            void Add(string section, string category, string name, decimal price, decimal? second = null,
                     bool hot = false, bool cold = false, string? desc = null)
            {
                products.Add(new Product
                {
                    ProductGroupId = ProductGroupIds.Cafe,
                    MenuSection = section,
                    MenuCategory = category,
                    Name = name,
                    Price = price * 1000,             // menu prices are in thousand Toman
                    SecondaryPrice = second * 1000,
                    IsHot = hot,
                    IsCold = cold,
                    Description = desc,
                    IsAvailable = true,
                    SortOrder = order += 10
                });
            }

            const string food = "خوراکی", drinks = "نوشیدنی", cakes = "کیک‌ها", syrups = "سیروپ‌ها";
            const string pieces = "۲ تکه و ۴ تکه";

            Add(food, food, "نیمرو", 310, hot: true);
            Add(food, food, "نیمرو بیکن", 390, hot: true);
            Add(food, food, "املت", 370, hot: true);
            Add(food, food, "املت قارچ", 345, hot: true);
            Add(food, food, "املت پپرونی", 430, hot: true);
            Add(food, food, "تست شکلات", 230, hot: true);
            Add(food, food, "تست کره مربا", 250, hot: true);
            Add(food, food, "تست پنیر زیتون", 260, hot: true);
            Add(food, food, "تست تخم مرغ", 300, hot: true);
            Add(food, food, "فرنچ تست", 330, hot: true, desc: "با تاپر انتخابی");
            Add(food, food, "تست بیکن", 345, 495, hot: true, desc: pieces);
            Add(food, food, "تست پپرونی", 345, 495, hot: true, desc: pieces);
            Add(food, food, "بورک گوشت", 500, 850, hot: true, desc: pieces);
            Add(food, food, "بشقاب مزه و آبجو", 980);

            const string espresso = "بر پایه اسپرسو";
            Add(drinks, espresso, "اسپرسو", 170, hot: true, cold: true);
            Add(drinks, espresso, "اسپرسو دارچینی", 175, hot: true);
            Add(drinks, espresso, "آمریکانو", 190, hot: true, cold: true);
            Add(drinks, espresso, "اسپرسو ماکیاتو", 185, hot: true);
            Add(drinks, espresso, "کورتادو", 205, hot: true);
            Add(drinks, espresso, "کاپوچینو", 230, hot: true);
            Add(drinks, espresso, "لاته", 230, 250, hot: true, cold: true);
            Add(drinks, espresso, "فلت وایت", 230, hot: true);
            Add(drinks, espresso, "آفوگاتو", 280, cold: true);
            Add(drinks, espresso, "ترک", 170, hot: true);

            const string tea = "چای بار";
            Add(drinks, tea, "چای ایرانی", 100, hot: true);
            Add(drinks, tea, "چای لیمو عسل", 220, hot: true);
            Add(drinks, tea, "چای ترش", 180, 200, hot: true, cold: true);
            Add(drinks, tea, "چای دارچین", 180, 200, hot: true, cold: true);
            Add(drinks, tea, "چای انگلیسی", 260, hot: true);
            Add(drinks, tea, "چای سبز", 225, 240, hot: true, cold: true);
            Add(drinks, tea, "چای هل", 250, hot: true);
            Add(drinks, tea, "چای گل گاو زبان", 250, hot: true);
            Add(drinks, tea, "چای کرک", 230, hot: true);
            Add(drinks, tea, "چای ماسالا", 230, hot: true);
            Add(drinks, tea, "چای ماچا", 250, 280, hot: true, cold: true);

            const string hotDrinks = "نوشیدنی‌های گرم";
            Add(drinks, hotDrinks, "شیر عسل دارچین", 150, hot: true);
            Add(drinks, hotDrinks, "هات چاکلت", 230, hot: true, cold: true);
            Add(drinks, hotDrinks, "ماچا لاته", 280, 310, hot: true, cold: true);
            Add(drinks, hotDrinks, "ماچا لاته عسل", 310, 350, hot: true, cold: true);

            const string herbal = "دمنوش";
            Add(drinks, herbal, "آرامش", 230, hot: true, desc: "گل گاوزبان، هل، به‌لیمو، چای ترش");
            Add(drinks, herbal, "انرژی", 240, hot: true, desc: "به‌لیمو، دارچین، قهوه، چای سبز");
            Add(drinks, herbal, "سرماخوردگی", 250, hot: true, desc: "لیمو، عسل، به‌لیمو، دارچین");

            const string coldBar = "بار سرد";
            Add(drinks, coldBar, "شربت سکنجبین", 200, cold: true);
            Add(drinks, coldBar, "آیس تی", 220, cold: true);
            Add(drinks, coldBar, "لیموناد", 230, cold: true);
            Add(drinks, coldBar, "موهیتو", 245, cold: true);
            Add(drinks, coldBar, "بداهه", 250, cold: true);
            Add(drinks, coldBar, "انار پرتغال", 320, cold: true);
            Add(drinks, coldBar, "کبود", 380, cold: true);
            Add(drinks, coldBar, "مکزیکو", 420, cold: true);

            const string cakeCat = "کیک و دسر";
            Add(cakes, cakeCat, "سن سباستین", 250);
            Add(cakes, cakeCat, "تیرامیسو", 260);
            Add(cakes, cakeCat, "پاپس کوکی", 260);
            Add(cakes, cakeCat, "کوکی فرایز", 260, desc: "با سس انتخابی");
            Add(cakes, cakeCat, "جار شکلاتی", 270);
            Add(cakes, cakeCat, "جار فلیک", 270);

            Add(syrups, syrups, "شکلات", 30);
            Add(syrups, syrups, "کارامل", 30);
            Add(syrups, syrups, "فندق", 40);
            Add(syrups, syrups, "توت فرنگی", 45);
            Add(syrups, syrups, "نارگیل", 50);
            Add(syrups, syrups, "وانیل", 50);
            Add(syrups, syrups, "مربا", 50);
            Add(syrups, syrups, "عسل", 60);
            Add(syrups, syrups, "بستنی", 80);

            context.Products.AddRange(products);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} cafe menu items.", products.Count);
        }

        // Development only (Seed:DemoShopProducts): sample items so the shops are not empty while testing.
        private static async Task SeedDemoShop(HaparotContext context, ILogger logger)
        {
            if (await context.Products.IgnoreQueryFilters()
                    .AnyAsync(p => p.ProductGroupId == ProductGroupIds.Bakery || p.ProductGroupId == ProductGroupIds.Accessory))
                return;

            var demo = new[]
            {
                (ProductGroupIds.Bakery, "کیک خامه شکلاتی خیس", "یه برش شکلات خالص، خیس و نرم", 185000m, "/img/sticker-yellow-1.webp"),
                (ProductGroupIds.Bakery, "چیز کیک لوتوس", "با کرامبل بیسکویت لوتوس", 210000m, "/img/sticker-green.webp"),
                (ProductGroupIds.Bakery, "پای سیب", "دارچینی، گرم، خونگی", 160000m, "/img/sticker-yellow-2.webp"),
                (ProductGroupIds.Bakery, "کوکی هل دارچین", "بسته ۴ عددی", 120000m, "/img/mascot-smile.webp"),
                (ProductGroupIds.Bakery, "کوکی اسپرسو", "برای قهوه‌دوست‌ها", 125000m, "/img/sticker-yellow-1.webp"),
                (ProductGroupIds.Bakery, "دسر گل فرانسوی", "خوشگل‌ترین دسر هپروت", 230000m, "/img/sticker-green.webp"),
                (ProductGroupIds.Accessory, "استیکر گل هپروت", "ضدآب، مناسب لپ‌تاپ و قمقمه", 45000m, "/img/sticker-green.webp"),
                (ProductGroupIds.Accessory, "ماگ سرامیکی هپروت", "۳۵۰ میلی‌لیتر، دست‌ساز", 390000m, "/img/mascot-cup.webp"),
                (ProductGroupIds.Accessory, "پیکسل گل خندون", "قطر ۵.۸ سانتی‌متر", 60000m, "/img/sticker-yellow-2.webp"),
                (ProductGroupIds.Accessory, "توت‌بگ پارچه‌ای", "کتان ضخیم با چاپ دستی", 340000m, "/img/sticker-qr.webp"),
                (ProductGroupIds.Accessory, "دفترچه نقاشی هپروت", "۸۰ برگ، کاغذ کرم", 210000m, "/img/mascot-smile.webp"),
            };

            var i = 0;
            foreach (var (group, name, desc, price, img) in demo)
            {
                context.Products.Add(new Product
                {
                    ProductGroupId = group,
                    Name = name,
                    Description = desc,
                    Price = price,
                    StockQuantity = 25,
                    IsAvailable = true,
                    IsFeatured = i % 2 == 0,
                    ImageUrl = img,
                    SortOrder = i++ * 10
                });
            }
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded demo shop products (development only).");
        }
    }
}
