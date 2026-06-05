using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using TradeVerse.Data;
using TradeVerse.Models;
using TradeVerse.ViewModels;

namespace TradeVerse.Controllers
{
    [Authorize(Roles = "Exporter")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public ProductsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _userManager = userManager;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: /Products
        public async Task<IActionResult> Index()
        {
            var userId = _userManager.GetUserId(User);
            var products = await _context.Products
                                         .Where(p => p.ExporterId == userId)
                                         .Include(p => p.Category)
                                         .ToListAsync();
            return View(products);
        }

        // GET: Products/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();
            var userId = _userManager.GetUserId(User);
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id && m.ExporterId == userId);
            if (product == null) return Forbid();
            return View(product);
        }

        // GET: Products/Create
        public IActionResult Create()
        {
            var viewModel = new ProductCreateViewModel
            {
                Categories = new SelectList(_context.Categories, "Id", "Name")
            };
            return View(viewModel);
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductCreateViewModel viewModel)
        {
            if (ModelState.IsValid)
            {
                string imageUrl = await UploadFile(viewModel.ImageFile);
                var product = new Product
                {
                    Name = viewModel.Name,
                    Description = viewModel.Description,
                    Price = viewModel.Price,
                    CategoryId = viewModel.CategoryId,
                    ExporterId = _userManager.GetUserId(User),
                    ImageUrl = imageUrl,
                    IsAvailable = true // التأكد من أن المنتج متاح عند إنشائه
                };
                _context.Add(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم إضافة المنتج بنجاح!";
                return RedirectToAction(nameof(Index));
            }
            viewModel.Categories = new SelectList(_context.Categories, "Id", "Name", viewModel.CategoryId);
            return View(viewModel);
        }

        // ==================================================
        // ===          التصحيح الرئيسي موجود هنا           ===
        // ==================================================
        // GET: Products/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var product = await _context.Products.FindAsync(id);

            // التحقق من أن المنتج موجود وأن المستخدم الحالي هو مالكه
            if (product == null || product.ExporterId != _userManager.GetUserId(User))
            {
                return Forbid(); // أو NotFound() حسب منطق الأمان المفضل
            }

            // إنشاء ViewModel من بيانات المنتج
            var viewModel = new ProductEditViewModel
            {
                Id = product.Id,
                Name = product.Name,
                Description = product.Description,
                Price = product.Price,
                CategoryId = product.CategoryId,
                ExistingImageUrl = product.ImageUrl,
                Categories = new SelectList(_context.Categories, "Id", "Name", product.CategoryId)
            };

            return View(viewModel); // إرسال الـ ViewModel الصحيح إلى الواجهة
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductEditViewModel viewModel)
        {
            if (id != viewModel.Id) return NotFound();

            var userId = _userManager.GetUserId(User);
            var originalProduct = await _context.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);

            if (originalProduct == null || originalProduct.ExporterId != userId)
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    var productToUpdate = await _context.Products.FindAsync(id);
                    productToUpdate.Name = viewModel.Name;
                    productToUpdate.Description = viewModel.Description;
                    productToUpdate.Price = viewModel.Price;
                    productToUpdate.CategoryId = viewModel.CategoryId;

                    if (viewModel.ImageFile != null)
                    {
                        if (!string.IsNullOrEmpty(originalProduct.ImageUrl))
                        {
                            DeleteFile(originalProduct.ImageUrl);
                        }
                        productToUpdate.ImageUrl = await UploadFile(viewModel.ImageFile);
                    }

                    _context.Update(productToUpdate);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "تم تعديل المنتج بنجاح!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Products.Any(e => e.Id == viewModel.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
            }

            viewModel.Categories = new SelectList(_context.Categories, "Id", "Name", viewModel.CategoryId);
            return View(viewModel);
        }

        // GET: Products/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var product = await _context.Products
                .Include(p => p.Category)
                .FirstOrDefaultAsync(m => m.Id == id && m.ExporterId == _userManager.GetUserId(User));
            if (product == null) return Forbid();
            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null && product.ExporterId == _userManager.GetUserId(User))
            {
                if (!string.IsNullOrEmpty(product.ImageUrl)) DeleteFile(product.ImageUrl);
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = "تم حذف المنتج بنجاح.";
            }
            return RedirectToAction(nameof(Index));
        }

        private async Task<string> UploadFile(IFormFile file)
        {
            if (file == null) return null;
            string uniqueFileName = Guid.NewGuid().ToString() + "_" + Path.GetExtension(file.FileName);
            string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images", "products");
            string filePath = Path.Combine(uploadsFolder, uniqueFileName);
            if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);
            await using (var fileStream = new FileStream(filePath, FileMode.Create)) { await file.CopyToAsync(fileStream); }
            return Path.Combine("images", "products", uniqueFileName).Replace('\\', '/');
        }

        private void DeleteFile(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath)) return;
            var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, relativePath.TrimStart('/'));
            if (System.IO.File.Exists(fullPath)) System.IO.File.Delete(fullPath);
        }
    }
}
