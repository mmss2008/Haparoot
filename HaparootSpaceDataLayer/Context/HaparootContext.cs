using HaparootSpaceDataLayer.Entities;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace HaparootSpaceDataLayer.Context
{
    public class HaparotContext : DbContext
    {
        public HaparotContext(DbContextOptions<HaparotContext> options) : base(options)
        {

        }
        #region DbSets
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<ProductGroup> ProductGroups { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Order> Orders { get; set; }

        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<Payment> Payments { get; set; }
        public DbSet<OtpCode> OtpCodes { get; set; }
        public DbSet<CollabRequest> CollabRequests { get; set; }
        #endregion

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);
            const string schema = "haparot_db";
            modelBuilder.HasDefaultSchema(schema);
            #region Table Mapping
            modelBuilder.Entity<User>().ToTable("Users", schema);
            modelBuilder.Entity<Cart>().ToTable("Carts", schema);
            modelBuilder.Entity<CartItem>().ToTable("CartItems", schema);
            modelBuilder.Entity<Order>().ToTable("Orders", schema);
            modelBuilder.Entity<OrderItem>().ToTable("OrderItems", schema);
            modelBuilder.Entity<Payment>().ToTable("Payments", schema);
            modelBuilder.Entity<Product>().ToTable("Products", schema);
            modelBuilder.Entity<ProductGroup>().ToTable("ProductGroups", schema);
            modelBuilder.Entity<Role>().ToTable("Roles", schema);
            modelBuilder.Entity<OtpCode>().ToTable("OtpCodes", schema);
            modelBuilder.Entity<CollabRequest>().ToTable("CollabRequests", schema);
            #endregion

            #region Relations

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany(r => r.Users)
                .HasForeignKey(u => u.RoleId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Cart>()
                .HasOne(c => c.User)
                .WithMany(u => u.Carts)
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.Cart)
                .WithMany(c => c.Items)
                .HasForeignKey(ci => ci.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<CartItem>()
                .HasOne(ci => ci.Product)
                .WithMany(p => p.CartItems)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany()
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.Items)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<OrderItem>()
                .HasOne(oi => oi.Product)
                .WithMany()
                .HasForeignKey(oi => oi.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Payment>()
                .HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<Product>()
                .HasOne(p => p.ProductGroup)
                .WithMany(pg => pg.Products)
                .HasForeignKey(p => p.ProductGroupId)
                .OnDelete(DeleteBehavior.Restrict);
            #endregion

            #region Indexes
            modelBuilder.Entity<User>()
                .HasIndex(u => u.PhoneNumber)
                .IsUnique();

            modelBuilder.Entity<Order>()
                .HasIndex(o => o.TrackingCode)
                .IsUnique();

            modelBuilder.Entity<Product>()
                .HasIndex(p => new { p.ProductGroupId, p.IsAvailable });

            modelBuilder.Entity<OtpCode>()
                .HasIndex(o => new { o.PhoneNumber, o.CreatedAt });

            modelBuilder.Entity<OtpCode>()
                .HasIndex(o => new { o.RequestIp, o.CreatedAt });
            #endregion

            #region Query Filters
            modelBuilder.Entity<Cart>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<CartItem>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<User>().HasQueryFilter(x => x.IsActive);
            modelBuilder.Entity<Role>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<Order>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<OrderItem>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<Product>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<ProductGroup>().HasQueryFilter(x => !x.IsDeleted);
            modelBuilder.Entity<CollabRequest>().HasQueryFilter(x => !x.IsDeleted);
            #endregion

            #region Seed Data
            // Fixed ids so code can rely on them (see RoleIds / ProductGroupIds).
            modelBuilder.Entity<Role>().HasData(
                new Role { Id = RoleIds.RegularUser, Name = RoleType.RegularUser, DisplayName = "کاربر" },
                new Role { Id = RoleIds.Admin, Name = RoleType.Admin, DisplayName = "ادمین" },
                new Role { Id = RoleIds.SuperAdmin, Name = RoleType.SuperAdmin, DisplayName = "سوپرادمین" });

            modelBuilder.Entity<ProductGroup>().HasData(
                new ProductGroup { Id = ProductGroupIds.Cafe, Name = ProductGroupType.CafeProducts, DisplayName = "کافه" },
                new ProductGroup { Id = ProductGroupIds.Accessory, Name = ProductGroupType.AccessoryProducts, DisplayName = "خنزر پنزر فروشی" },
                new ProductGroup { Id = ProductGroupIds.Bakery, Name = ProductGroupType.BakeryProducts, DisplayName = "خوردنی فروشی" });
            #endregion
        }
    }

    public static class RoleIds
    {
        public const int RegularUser = 1;
        public const int Admin = 2;
        public const int SuperAdmin = 3;
    }

    public static class ProductGroupIds
    {
        public const int Cafe = 1;
        public const int Accessory = 2;
        public const int Bakery = 3;
    }
}
