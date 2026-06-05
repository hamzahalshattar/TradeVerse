using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeVerse.AI;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    public class MarketplaceController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RecommendationService _recommendationService;

        public MarketplaceController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, RecommendationService recommendationService)
        {
            _context = context;
            _userManager = userManager;
            _recommendationService = recommendationService;
        }

        // GET: Marketplace
        public async Task<IActionResult> Index(string searchString, int? categoryId)
        {
            var products = from p in _context.Products.Include(p => p.Category) select p;

            if (!string.IsNullOrEmpty(searchString))
            {
                products = products.Where(s => s.Name.Contains(searchString) || s.Description.Contains(searchString));
            }

            if (categoryId.HasValue)
            {
                products = products.Where(x => x.CategoryId == categoryId);
            }

            ViewBag.Categories = await _context.Categories.ToListAsync();
            ViewBag.CurrentSearch = searchString;
            ViewBag.CurrentCategory = categoryId;

            return View(await products.ToListAsync());
        }

        // GET: Marketplace/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Exporter)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            // --- التحقق من الشراء ---
            bool hasPurchased = false;
            if (User.Identity.IsAuthenticated && User.IsInRole("Importer"))
            {
                var userId = _userManager.GetUserId(User);

                // ==================================================
                // ===          التصحيح الرئيسي موجود هنا           ===
                // ==================================================
                // الكود الصحيح: يتحقق فقط من أن المستخدم قد اشترى المنتج،
                // بغض النظر عن حالة الطلب (Processing, Shipped, Delivered).
                hasPurchased = await _context.Orders
                    .AnyAsync(o => o.ImporterId == userId && o.OrderDetails.Any(od => od.ProductId == id));
            }
            ViewBag.HasPurchased = hasPurchased;
            // --- نهاية التصحيح ---

            // جلب التقييمات
            var reviews = await _context.Reviews
                                        .Where(r => r.ProductId == id)
                                        .Include(r => r.Importer)
                                        .OrderByDescending(r => r.ReviewDate)
                                        .ToListAsync();
            ViewBag.Reviews = reviews;
            ViewBag.AverageRating = reviews.Any() ? reviews.Average(r => r.Rating) : 0;
            ViewBag.ReviewsCount = reviews.Count;

            // جلب توصيات الذكاء الاصطناعي
            var recommendedProductIds = _recommendationService.GetRecommendations(id.Value, 4);
            ViewBag.RecommendedProducts = await _context.Products
                                                        .Where(p => recommendedProductIds.Contains(p.Id) && p.Id != id)
                                                        .ToListAsync();

            return View(product);
        }
    }
}
