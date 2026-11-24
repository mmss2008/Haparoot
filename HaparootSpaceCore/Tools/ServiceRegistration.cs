using HaparootSpaceCore.Interfaces;
using HaparootSpaceCore.Services;
using HaparootSpaceDataLayer.Context;
using HaparootSpaceDataLayer.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace HaparootSpaceCore.Tools
{
    // One place that wires DataLayer + Core, used by both the MVC site and the Blazor menu.
    public static class ServiceRegistration
    {
        public static bool UsesSqlite(IConfiguration config) =>
            string.Equals(config["Database:Provider"], "Sqlite", StringComparison.OrdinalIgnoreCase);

        public static IServiceCollection AddHaparootCore(this IServiceCollection services, IConfiguration config)
        {
            var connectionString = config.GetConnectionString("Haparoot")
                ?? throw new InvalidOperationException("ConnectionStrings:Haparoot is not configured.");

            services.AddDbContext<HaparotContext>(options =>
            {
                if (UsesSqlite(config))
                    options.UseSqlite(connectionString);
                else
                    options.UseSqlServer(connectionString, sql => sql.CommandTimeout(30));

                options.ConfigureWarnings(w => w
                    .Ignore(CoreEventId.PossibleIncorrectRequiredNavigationWithQueryFilterInteractionWarning)
                    // Local SQLite runs only: the "haparot_db" schema is meant for SQL Server.
                    .Ignore(SqliteEventId.SchemaConfiguredWarning));
            });

            services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

            services.AddScoped<IUser, UserServices>();
            services.AddScoped<IRole, RoleServices>();
            services.AddScoped<ICart, CartServices>();
            services.AddScoped<ICartItem, CartItemServices>();
            services.AddScoped<IOrder, OrderServices>();
            services.AddScoped<IOrderItem, OrderItemServices>();
            services.AddScoped<IPayment, PaymentServices>();
            services.AddScoped<IProduct, ProductServices>();
            services.AddScoped<IProductGroup, ProductGroupServices>();
            services.AddScoped<IOtp, OtpServices>();
            services.AddScoped<ICollabRequest, CollabRequestServices>();

            var sms = config.GetSection("Sms").Get<SmsOptions>() ?? new SmsOptions();
            services.AddSingleton(sms);
            switch (sms.Provider.ToLowerInvariant())
            {
                case "kavenegar":
                    services.AddHttpClient<ISmsSender, KavenegarSmsSender>(c => c.Timeout = TimeSpan.FromSeconds(15));
                    break;
                case "smsir":
                    services.AddHttpClient<ISmsSender, SmsIrSender>(c => c.Timeout = TimeSpan.FromSeconds(15));
                    break;
                default:
                    services.AddScoped<ISmsSender, LogSmsSender>();
                    break;
            }

            return services;
        }
    }
}
