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
    [Authorize(Policy = "IsApprovedShipper")]
    public class LogisticsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public LogisticsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // لوحة التحكم الرئيسية للشاحن
        public async Task<IActionResult> Dashboard()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);
            if (shipper == null) return Challenge();

            var orders = _context.Orders.Where(o => o.ShippingCompanyId == shipper.Id);

            var viewModel = new LogisticsDashboardViewModel
            {
                CompanyName = shipper.CompanyName,
                PendingShipmentsCount = await orders.CountAsync(o => o.Status == OrderStatus.Processing),
                InTransitShipmentsCount = await orders.CountAsync(o => o.Status == OrderStatus.Shipped),
                DeliveredShipmentsCount = await orders.CountAsync(o => o.Status == OrderStatus.Delivered)
            };

            return View(viewModel);
        }

        // عرض الشحنات الجديدة (قيد التجهيز)
        public async Task<IActionResult> PendingShipments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);
            if (shipper == null) return Challenge();

            var pendingOrders = await _context.Orders
                .Where(o => o.ShippingCompanyId == shipper.Id && o.Status == OrderStatus.Processing)
                .Include(o => o.Importer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(pendingOrders);
        }

        // بدء عملية الشحن
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> StartShipment(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.ShippingCompanyId == shipper.Id);

            if (order != null && order.Status == OrderStatus.Processing)
            {
                order.Status = OrderStatus.Shipped;
                _context.Update(order);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"تم بدء عملية شحن الطلب رقم #{order.Id} بنجاح.";
            }
            else
            {
                TempData["ErrorMessage"] = "الطلب غير موجود أو لا يمكن بدء شحنه.";
            }

            return RedirectToAction(nameof(PendingShipments));
        }

        // عرض الشحنات قيد التوصيل
        public async Task<IActionResult> InTransitShipments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);
            if (shipper == null) return Challenge();

            var inTransitOrders = await _context.Orders
                .Where(o => o.ShippingCompanyId == shipper.Id && o.Status == OrderStatus.Shipped)
                .Include(o => o.Importer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(inTransitOrders);
        }

        // تحديد الطلب كمكتمل (تم التوصيل)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsDelivered(int orderId)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.ShippingCompanyId == shipper.Id);

            if (order != null && order.Status == OrderStatus.Shipped)
            {
                order.Status = OrderStatus.Delivered;
                _context.Update(order);
                await _context.SaveChangesAsync();
                TempData["SuccessMessage"] = $"تم توصيل الطلب رقم #{order.Id} بنجاح.";
            }
            else
            {
                TempData["ErrorMessage"] = "الطلب غير موجود أو لا يمكن تحديث حالته.";
            }

            return RedirectToAction(nameof(InTransitShipments));
        }

        // عرض سجل الشحنات المكتملة
        public async Task<IActionResult> DeliveredShipments()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.FirstOrDefaultAsync(s => s.UserId == userId);

            if (shipper == null) return Challenge();

            var deliveredOrders = await _context.Orders
                .Where(o => o.ShippingCompanyId == shipper.Id && o.Status == OrderStatus.Delivered)
                .Include(o => o.Importer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(deliveredOrders);
        }

        // عرض الملف الشخصي للشاحن
        public async Task<IActionResult> MyProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies
                .Include(s => s.User)
                .FirstOrDefaultAsync(s => s.UserId == userId);

            if (shipper == null)
            {
                return NotFound("ملف الشحن غير موجود.");
            }

            return View(shipper);
        }

        // GET: /Logistics/EditProfile
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var shipper = await _context.ShippingCompanies.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId);

            if (shipper == null)
            {
                return NotFound();
            }

            return View(shipper);
        }

        // POST: /Logistics/EditProfile
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(int id, [Bind("Id,UserId,CompanyName,ServicesDescription,CoveredRegions,IsApproved,LogoUrl")] ShippingCompany shippingCompany)
        {
            var currentUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (shippingCompany.UserId != currentUserId || id != shippingCompany.Id)
            {
                return Forbid();
            }

            ModelState.Remove("User");

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(shippingCompany);
                    await _context.SaveChangesAsync();
                    TempData["SuccessMessage"] = "تم تحديث ملفك الشخصي بنجاح.";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.ShippingCompanies.Any(e => e.Id == shippingCompany.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(MyProfile));
            }
            return View(shippingCompany);
        }
    }
}
