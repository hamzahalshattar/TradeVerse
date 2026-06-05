using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    [Authorize(Roles = "Importer")]
    public class ReviewController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ReviewController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Review/Create
        public async Task<IActionResult> Create(int productId)
        {
            var userId = _userManager.GetUserId(User);

            var hasPurchased = await _context.Orders
                .AnyAsync(o => o.ImporterId == userId && o.Status == OrderStatus.Delivered && o.OrderDetails.Any(od => od.ProductId == productId));

            if (!hasPurchased)
            {
                TempData["ErrorMessage"] = "عذراً، يمكنك فقط تقييم المنتجات التي تم توصيلها بالفعل.";
                return RedirectToAction("Details", "Marketplace", new { id = productId });
            }

            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            var existingReview = await _context.Reviews
                .FirstOrDefaultAsync(r => r.ProductId == productId && r.ImporterId == userId);

            if (existingReview != null)
            {
                return RedirectToAction("Edit", new { id = existingReview.Id });
            }

            var viewModel = new Review
            {
                ProductId = productId,
                Product = product
            };

            return View(viewModel);
        }

        // POST: Review/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProductId,Rating,Comment")] Review review)
        {
            var userId = _userManager.GetUserId(User);

            ModelState.Remove("Importer");
            ModelState.Remove("Product");
            ModelState.Remove("ImporterId");

            if (ModelState.IsValid)
            {
                review.ImporterId = userId;
                review.ReviewDate = DateTime.UtcNow;

                _context.Add(review);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "شكراً لك! تم إضافة تقييمك بنجاح.";
                return RedirectToAction("Details", "Marketplace", new { id = review.ProductId });
            }

            review.Product = await _context.Products.FindAsync(review.ProductId);
            return View(review);
        }

        // GET: Review/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var userId = _userManager.GetUserId(User);
            var review = await _context.Reviews.Include(r => r.Product).FirstOrDefaultAsync(r => r.Id == id);

            if (review == null || review.ImporterId != userId)
            {
                return Forbid();
            }

            return View(review);
        }

        // ==================================================
        // ===          التصحيح الرئيسي موجود هنا           ===
        // ==================================================
        // POST: Review/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, int Rating, string Comment)
        {
            var userId = _userManager.GetUserId(User);
            var reviewToUpdate = await _context.Reviews.FirstOrDefaultAsync(r => r.Id == id);

            if (reviewToUpdate == null || reviewToUpdate.ImporterId != userId)
            {
                return Forbid();
            }

            // تحديث البيانات يدويًا لضمان الأمان
            reviewToUpdate.Rating = Rating;
            reviewToUpdate.Comment = Comment;
            // يمكنك تحديث تاريخ المراجعة إذا أردت
            // reviewToUpdate.ReviewDate = DateTime.UtcNow;

            _context.Update(reviewToUpdate);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تعديل تقييمك بنجاح.";
            return RedirectToAction("Details", "Marketplace", new { id = reviewToUpdate.ProductId });
        }
    }
}
