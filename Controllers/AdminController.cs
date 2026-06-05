using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradeVerse.Data;
using TradeVerse.Models;
using TradeVerse.ViewModels;

namespace TradeVerse.Controllers
{
    [Authorize(Policy = "IsAdmin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public AdminController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // ==================================================
        // ===            لوحة التحكم الرئيسية            ===
        // ==================================================
        public async Task<IActionResult> Index()
        {
            var deliveredOrders = _context.Orders.Where(o => o.Status == OrderStatus.Delivered);
            var allReviews = _context.Reviews;

            var viewModel = new DashboardViewModel
            {
                TotalRevenue = (await deliveredOrders.ToListAsync()).Sum(o => o.OrderTotal),
                TotalOrders = await _context.Orders.CountAsync(),
                TotalProductsSold = await _context.OrderDetails.SumAsync(od => od.Quantity),
                AverageRating = allReviews.Any() ? await allReviews.AverageAsync(r => r.Rating) : 0,
                TopSellingProducts = await _context.OrderDetails
                    .GroupBy(od => od.Product.Name)
                    .Select(g => new ProductSalesData
                    {
                        ProductName = g.Key,
                        TotalQuantitySold = g.Sum(od => od.Quantity)
                    })
                    .OrderByDescending(p => p.TotalQuantitySold)
                    .Take(5)
                    .ToListAsync()
            };

            return View(viewModel);
        }

        // ==================================================
        // ===           قسم إدارة المستخدمين            ===
        // ==================================================
        public async Task<IActionResult> ManageUsers(string searchString)
        {
            ViewData["CurrentFilter"] = searchString;
            var usersQuery = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                usersQuery = usersQuery.Where(u => u.FirstName.Contains(searchString)
                                               || u.LastName.Contains(searchString)
                                               || u.Email.Contains(searchString));
            }

            var users = await usersQuery.ToListAsync();
            var userViewModels = users.Select(user => new UserViewModel
            {
                Id = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                UserType = user.UserType,
                IsEmailConfirmed = user.EmailConfirmed
            }).ToList();

            return View(userViewModels);
        }

        public async Task<IActionResult> UserDetails(string id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            ViewBag.Products = await _context.Products.Where(p => p.ExporterId == id).OrderByDescending(p => p.Id).Take(5).ToListAsync();
            ViewBag.Orders = await _context.Orders.Where(o => o.ImporterId == id).OrderByDescending(o => o.OrderDate).Take(5).ToListAsync();

            return View(user);
        }

        public async Task<IActionResult> DeleteUser(string id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();

            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (user.Id == currentUserId)
            {
                TempData["ErrorMessage"] = "لا يمكنك حذف حسابك الخاص.";
                return RedirectToAction(nameof(ManageUsers));
            }
            return View(user);
        }

        [HttpPost, ActionName("DeleteUser")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteUserConfirmed(string id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null)
            {
                _context.Users.Remove(user);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم حذف المستخدم بنجاح!";
            }
            return RedirectToAction(nameof(ManageUsers));
        }

        // ==================================================
        // ===            قسم إدارة المنتجات             ===
        // ==================================================
        public async Task<IActionResult> ManageProducts(string searchString)
        {
            ViewData["CurrentFilter"] = searchString;
            var productsQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Exporter)
                .AsQueryable();

            if (!string.IsNullOrEmpty(searchString))
            {
                productsQuery = productsQuery.Where(p => p.Name.Contains(searchString));
            }

            var products = await productsQuery.ToListAsync();
            var productViewModels = products.Select(p => new AdminProductViewModel
            {
                Id = p.Id,
                Name = p.Name,
                Price = p.Price,
                CategoryName = p.Category?.Name ?? "N/A",
                ExporterName = $"{p.Exporter?.FirstName} {p.Exporter?.LastName}",
                IsAvailable = p.IsAvailable
            }).ToList();

            return View(productViewModels);
        }

        public async Task<IActionResult> ProductDetails(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.Include(p => p.Category).Include(p => p.Exporter).FirstOrDefaultAsync(m => m.Id == id);
            if (product == null) return NotFound();
            return View(product);
        }

        public async Task<IActionResult> DeleteProduct(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products.Include(p => p.Category).Include(p => p.Exporter).FirstOrDefaultAsync(m => m.Id == id);
            if (product == null) return NotFound();
            return View(product);
        }

        [HttpPost, ActionName("DeleteProduct")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteProductConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم حذف المنتج بنجاح!";
            }
            return RedirectToAction(nameof(ManageProducts));
        }

        // ==================================================
        // ===             قسم إدارة الطلبات              ===
        // ==================================================
        public async Task<IActionResult> ManageOrders()
        {
            var orders = await _context.Orders.Include(o => o.Importer).Include(o => o.OrderDetails).OrderByDescending(o => o.OrderDate).ToListAsync();
            var orderViewModels = orders.Select(o => new AdminOrderViewModel
            {
                Id = o.Id,
                OrderDate = o.OrderDate,
                ImporterName = $"{o.Importer?.FirstName} {o.Importer?.LastName}",
                NumberOfItems = o.OrderDetails.Sum(od => od.Quantity),
                OrderTotal = o.OrderTotal,
                Status = o.Status
            }).ToList();
            return View(orderViewModels);
        }

        public async Task<IActionResult> OrderDetails(int? id)
        {
            if (id == null) return NotFound();
            var order = await _context.Orders.Include(o => o.Importer).Include(o => o.OrderDetails).ThenInclude(od => od.Product).FirstOrDefaultAsync(m => m.Id == id);
            if (order == null) return NotFound();
            return View(order);
        }

        // ==================================================
        // ===             قسم إدارة الفئات               ===
        // ==================================================
        public async Task<IActionResult> ManageCategories()
        {
            var categories = await _context.Categories.ToListAsync();
            return View(categories);
        }

        public IActionResult CreateCategory() => View();

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory([Bind("Name")] Category category)
        {
            if (ModelState.IsValid)
            {
                _context.Add(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم إنشاء الفئة بنجاح!";
                return RedirectToAction(nameof(ManageCategories));
            }
            return View(category);
        }

        public async Task<IActionResult> EditCategory(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FindAsync(id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(int id, [Bind("Id,Name")] Category category)
        {
            if (id != category.Id) return NotFound();
            if (ModelState.IsValid)
            {
                _context.Update(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم تعديل الفئة بنجاح!";
                return RedirectToAction(nameof(ManageCategories));
            }
            return View(category);
        }

        public async Task<IActionResult> DeleteCategory(int? id)
        {
            if (id == null) return NotFound();
            var category = await _context.Categories.FirstOrDefaultAsync(m => m.Id == id);
            if (category == null) return NotFound();
            return View(category);
        }

        [HttpPost, ActionName("DeleteCategory")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategoryConfirmed(int id)
        {
            var category = await _context.Categories.FindAsync(id);
            if (category != null)
            {
                _context.Categories.Remove(category);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم حذف الفئة بنجاح!";
            }
            return RedirectToAction(nameof(ManageCategories));
        }

        // ==================================================
        // ===           قسم إدارة الشركاء اللوجستيين      ===
        // ==================================================
        public async Task<IActionResult> ManageShippers()
        {
            var shippers = await _context.ShippingCompanies
                .Include(s => s.User)
                .ToListAsync();
            return View(shippers);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApproveShipper(int id)
        {
            var shipper = await _context.ShippingCompanies.FindAsync(id);
            if (shipper != null)
            {
                shipper.IsApproved = true;
                _context.Update(shipper);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تمت الموافقة على شركة الشحن بنجاح!";
            }
            return RedirectToAction(nameof(ManageShippers));
        }

        public async Task<IActionResult> DeleteShipper(int? id)
        {
            if (id == null) return NotFound();
            var shipper = await _context.ShippingCompanies.Include(s => s.User).FirstOrDefaultAsync(m => m.Id == id);
            if (shipper == null) return NotFound();
            return View(shipper);
        }

        // --- الكود الصحيح هنا ---
        [HttpPost, ActionName("DeleteShipper")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteShipperConfirmed(int id)
        {
            var shipper = await _context.ShippingCompanies.FindAsync(id);
            if (shipper != null)
            {
                _context.ShippingCompanies.Remove(shipper);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم حذف شركة الشحن بنجاح.";
            }
            return RedirectToAction(nameof(ManageShippers));
        }
    }
}
