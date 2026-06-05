using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using TradeVerse.Data;
using TradeVerse.Models;
using TradeVerse.ViewModels;

namespace TradeVerse.Controllers
{
    [Authorize(Roles = "Exporter")]
    public class ExporterController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ExporterController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Exporter/Dashboard
        public async Task<IActionResult> Dashboard()
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            // Get all products for the current exporter
            var exporterProducts = _context.Products.Where(p => p.ExporterId == currentUserId);
            var exporterProductIds = await exporterProducts.Select(p => p.Id).ToListAsync();

            if (!exporterProductIds.Any())
            {
                // If the exporter has no products, show an empty dashboard
                return View(new ViewModels.DashboardViewModel());
            }

            // Get all order details that contain this exporter's products
            var relevantOrderDetails = _context.OrderDetails
                .Include(od => od.Product)
                .Where(od => exporterProductIds.Contains(od.ProductId));

            // Calculate Total Revenue
            // Fix: SQLite NotSupportedException by executing on client side
            var totalRevenue = relevantOrderDetails.ToList().Sum(od => od.Quantity * od.Price);

            // Calculate Total Orders (distinct orders containing at least one of the exporter's products)
            var totalOrders = await relevantOrderDetails.Select(od => od.OrderId).Distinct().CountAsync();

            // Calculate Total Products Sold
            // Fix: SQLite NotSupportedException by executing on client side
            var totalProductsSold = relevantOrderDetails.ToList().Sum(od => od.Quantity);

            // Calculate Average Rating
            var averageRating = await _context.Reviews
                .Where(r => exporterProductIds.Contains(r.ProductId))
                .AverageAsync(r => (double?)r.Rating) ?? 0.0;

            // Calculate Top 5 Selling Products
            var topSellingProducts = await relevantOrderDetails
                .GroupBy(od => od.Product.Name)
                .Select(g => new ViewModels.ProductSalesData
                {
                    ProductName = g.Key,
                    TotalQuantitySold = g.Sum(od => od.Quantity)
                })
                .OrderByDescending(p => p.TotalQuantitySold)
                .Take(5)
                .ToListAsync();

            var viewModel = new ViewModels.DashboardViewModel
            {
                TotalRevenue = totalRevenue,
                TotalOrders = totalOrders,
                TotalProductsSold = totalProductsSold,
                AverageRating = averageRating,
                TopSellingProducts = topSellingProducts
            };

            return View(viewModel);
        }
    }
}
