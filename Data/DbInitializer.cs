// File: Data/DbInitializer.cs
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Models;
using System.Security.Claims;

namespace TradeVerse.Data
{
    public static class DbInitializer
    {
        public static async Task Initialize(IServiceProvider serviceProvider)
        {
            Console.WriteLine("--- [DIAGNOSTIC] DbInitializer: Starting database initialization. ---");
            var context = serviceProvider.GetRequiredService<ApplicationDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.EnsureCreatedAsync();
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Database connection ensured.");

            if (context.Users.Any())
            {
                Console.WriteLine("[DIAGNOSTIC] DbInitializer: Database already has users. Seeding will be skipped.");
                return;
            }

            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Database is empty. Proceeding with seeding data.");

            // 1. إنشاء الأدوار
            string[] roleNames = { "Admin", "Exporter", "Importer", "Shipper" };
            foreach (var roleName in roleNames)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    await roleManager.CreateAsync(new IdentityRole(roleName));
                }
            }
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Roles created.");

            // 2. إنشاء المستخدمين (Admin, Exporter, Importer, Shipper)
            var adminUser = new ApplicationUser { UserName = "admin@tradeverse.com", Email = "admin@tradeverse.com", FirstName = "Admin", LastName = "User", EmailConfirmed = true, UserType = "Admin" };
            await userManager.CreateAsync(adminUser, "Admin@123");
            await userManager.AddToRoleAsync(adminUser, "Admin");
            await userManager.AddClaimAsync(adminUser, new Claim("UserType", "Admin"));

            var exporterUser = new ApplicationUser { UserName = "exporter@tradeverse.com", Email = "exporter@tradeverse.com", FirstName = "Global", LastName = "Exports", EmailConfirmed = true, UserType = "Exporter" };
            await userManager.CreateAsync(exporterUser, "Exporter@123");
            await userManager.AddToRoleAsync(exporterUser, "Exporter");
            await userManager.AddClaimAsync(exporterUser, new Claim("UserType", "Exporter"));

            var importerUser = new ApplicationUser { UserName = "importer@tradeverse.com", Email = "importer@tradeverse.com", FirstName = "Local", LastName = "Imports", EmailConfirmed = true, UserType = "Importer" };
            await userManager.CreateAsync(importerUser, "Importer@123");
            await userManager.AddToRoleAsync(importerUser, "Importer");
            await userManager.AddClaimAsync(importerUser, new Claim("UserType", "Importer"));

            var shipperUser = new ApplicationUser { UserName = "shipper@tradeverse.com", Email = "shipper@tradeverse.com", FirstName = "Speedy", LastName = "Logistics", EmailConfirmed = true, UserType = "Shipper" };
            await userManager.CreateAsync(shipperUser, "Shipper@123");
            await userManager.AddToRoleAsync(shipperUser, "Shipper");
            await userManager.AddClaimAsync(shipperUser, new Claim("UserType", "Shipper"));

            Console.WriteLine("[DIAGNOSTIC] DbInitializer: All user types created.");

            // 3. إنشاء الكيانات المرتبطة (ShippingCompany, Categories, Products, Orders)
            // ========================================================================
            // إضافة شركة الشحن إلى السياق (بدون حفظ)
            var shippingCompany = new ShippingCompany
            {
                UserId = shipperUser.Id,
                CompanyName = "Speedy Logistics",
                CoveredRegions = "All major cities",
                ServicesDescription = "Standard and express shipping services.",
                IsApproved = false
            };
            await context.ShippingCompanies.AddAsync(shippingCompany);
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: ShippingCompany record added to context.");

            // إضافة الفئات إلى السياق (بدون حفظ)
            var categories = new Category[]
            {
                new Category { Name = "Electronics" },
                new Category { Name = "Textiles" },
                new Category { Name = "Heavy Machinery" }
            };
            await context.Categories.AddRangeAsync(categories);
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Categories added to context.");

            // إضافة المنتجات إلى السياق (بدون حفظ)
            var products = new Product[]
            {
                new Product { Name = "Laptop Pro X", Description = "High-end laptop for professionals.", Price = 1200, Category = categories[0], ExporterId = exporterUser.Id, ImageUrl = "/images/products/default-product.png" },
                new Product { Name = "Organic Cotton T-Shirt", Description = "100% organic cotton.", Price = 25, Category = categories[1], ExporterId = exporterUser.Id, ImageUrl = "/images/products/default-product.png" }
            };
            await context.Products.AddRangeAsync(products);
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Products added to context.");

            // إضافة الطلب إلى السياق (بدون حفظ)
            var order1 = new Order { ImporterId = importerUser.Id, OrderDate = DateTime.UtcNow.AddDays(-10), Status = OrderStatus.Delivered, OrderTotal = (1 * 1200) + (5 * 25) };
            await context.Orders.AddAsync(order1);
            Console.WriteLine("[DIAGNOSTIC] DbInitializer: Order added to context.");

            // 4. حفظ كل شيء دفعة واحدة
            // =========================
            try
            {
                await context.SaveChangesAsync();
                Console.WriteLine("--- [SUCCESS] DbInitializer: First SaveChanges successful (Users, Shippers, Categories, Products, Orders). ---");

                // 5. إضافة تفاصيل الطلب (الآن بعد أن أصبح للطلب Id)
                // =================================================
                var orderDetails1 = new OrderDetail[]
                {
                    new OrderDetail { OrderId = order1.Id, ProductId = products[0].Id, Quantity = 1, Price = products[0].Price },
                    new OrderDetail { OrderId = order1.Id, ProductId = products[1].Id, Quantity = 5, Price = products[1].Price }
                };
                await context.OrderDetails.AddRangeAsync(orderDetails1);
                Console.WriteLine("[DIAGNOSTIC] DbInitializer: OrderDetails added to context.");

                // 6. حفظ التغييرات النهائية
                // =========================
                await context.SaveChangesAsync();
                Console.WriteLine("--- [SUCCESS] DbInitializer: Final SaveChanges successful (OrderDetails). Seeding complete. ---");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"!!! [FATAL ERROR] DbInitializer: An error occurred during SaveChanges: {ex.Message} !!!");
                if (ex.InnerException != null) { Console.WriteLine($"--- Inner Exception: {ex.InnerException.Message}"); }
            }
        }
    }
}
