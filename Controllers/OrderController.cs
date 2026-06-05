// لا حاجة لتغيير هذا الملف. الكود الحالي لديك صحيح.
// لقد تأكدت من وجود السطر التالي في دالة OrderDetails، وهو الأهم:
// .Include(o => o.ShippingCompany)

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe.Checkout;
using System.Security.Claims;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(ApplicationDbContext context, IConfiguration configuration, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _configuration = configuration;
            _userManager = userManager;
        }

        [HttpPost]
        [Authorize(Roles = "Importer")]
        public async Task<IActionResult> Checkout(int shippingCompanyId)
        {
            var userId = _userManager.GetUserId(User);
            var cart = await _context.Carts
                                     .Include(c => c.CartItems)
                                     .ThenInclude(ci => ci.Product)
                                     .FirstOrDefaultAsync(c => c.ImporterId == userId);

            if (cart == null || !cart.CartItems.Any())
            {
                TempData["ErrorMessage"] = "سلة المشتريات فارغة.";
                return RedirectToAction("Index", "Cart");
            }
            if (shippingCompanyId == 0)
            {
                TempData["ErrorMessage"] = "يرجى اختيار شركة شحن.";
                return RedirectToAction("Index", "Cart");
            }

            var order = new Order
            {
                ImporterId = userId,
                OrderDate = DateTime.UtcNow,
                OrderTotal = cart.CartItems.Sum(item => item.Quantity * item.Product.Price),
                Status = OrderStatus.Pending,
                ShippingCompanyId = shippingCompanyId,
                OrderDetails = cart.CartItems.Select(ci => new OrderDetail
                {
                    ProductId = ci.ProductId,
                    Quantity = ci.Quantity,
                    Price = ci.Product.Price
                }).ToList()
            };
            _context.Orders.Add(order);
            await _context.SaveChangesAsync();

            var stripeSecretKey = _configuration["Stripe:SecretKey"];
            Stripe.StripeConfiguration.ApiKey = stripeSecretKey;

            var lineItems = new List<SessionLineItemOptions>();
            foreach (var item in order.OrderDetails)
            {
                lineItems.Add(new SessionLineItemOptions
                {
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        UnitAmountDecimal = item.Price * 100,
                        Currency = "usd",
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = item.Product.Name,
                        },
                    },
                    Quantity = item.Quantity,
                });
            }

            var options = new SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = lineItems,
                Mode = "payment",
                SuccessUrl = Url.Action("OrderConfirmation", "Order", new { orderId = order.Id }, Request.Scheme) + "&sessionId={CHECKOUT_SESSION_ID}",
                CancelUrl = Url.Action("Index", "Cart", null, Request.Scheme),
                CustomerEmail = User.Identity.Name,
                ClientReferenceId = order.Id.ToString()
            };

            var service = new SessionService();
            Session session = await service.CreateAsync(options);

            order.StripeSessionId = session.Id;
            await _context.SaveChangesAsync();

            return Redirect(session.Url);
        }

        [Authorize(Roles = "Importer")]
        public async Task<IActionResult> OrderConfirmation(int orderId, string sessionId)
        {
            var order = await _context.Orders.FirstOrDefaultAsync(o => o.Id == orderId && o.StripeSessionId == sessionId);
            if (order == null)
            {
                return NotFound("الطلب غير موجود أو جلسة الدفع غير صالحة.");
            }

            var stripeSecretKey = _configuration["Stripe:SecretKey"];
            Stripe.StripeConfiguration.ApiKey = stripeSecretKey;
            var service = new SessionService();
            Session session = service.Get(sessionId);

            if (session.PaymentStatus == "paid")
            {
                if (order.Status == OrderStatus.Pending)
                {
                    order.Status = OrderStatus.Processing;
                    await _context.SaveChangesAsync();

                    var userId = _userManager.GetUserId(User);
                    var cart = await _context.Carts.Include(c => c.CartItems).FirstOrDefaultAsync(c => c.ImporterId == userId);
                    if (cart != null)
                    {
                        _context.CartItems.RemoveRange(cart.CartItems);
                        await _context.SaveChangesAsync();
                    }
                }

                ViewData["OrderId"] = order.Id;
                return View();
            }

            TempData["ErrorMessage"] = "عملية الدفع لم تكتمل أو تم إلغاؤها.";
            return RedirectToAction("Index", "Cart");
        }

        [Authorize(Roles = "Importer")]
        public async Task<IActionResult> MyOrders()
        {
            var userId = _userManager.GetUserId(User);
            var orders = await _context.Orders
                                       .Where(o => o.ImporterId == userId && o.Status != OrderStatus.Pending)
                                       .Include(o => o.OrderDetails)
                                       .ThenInclude(od => od.Product)
                                       .Include(o => o.ShippingCompany)
                                       .OrderByDescending(o => o.OrderDate)
                                       .ToListAsync();
            return View(orders);
        }

        [Authorize(Roles = "Exporter")]
        public async Task<IActionResult> IncomingOrders()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var orders = await _context.Orders
                .Where(o => o.Status != OrderStatus.Pending && o.OrderDetails.Any(od => od.Product.ExporterId == userId))
                .Include(o => o.Importer)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();
            return View(orders);
        }

        public async Task<IActionResult> OrderDetails(int? id)
        {
            if (id == null) return NotFound();
            var order = await _context.Orders
                .Include(o => o.Importer)
                .Include(o => o.ShippingCompany) // <-- هذا السطر موجود وجاهز
                .Include(o => o.OrderDetails)
                    .ThenInclude(od => od.Product)
                .FirstOrDefaultAsync(o => o.Id == id);
            if (order == null) return NotFound();
            var currentUserId = _userManager.GetUserId(User);
            bool isImporter = order.ImporterId == currentUserId;
            bool isExporterForThisOrder = order.OrderDetails.Any(od => od.Product.ExporterId == currentUserId);
            if (!isImporter && !isExporterForThisOrder && !User.IsInRole("Admin")) return Forbid();
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Exporter,Admin")]
        public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus status)
        {
            var order = await _context.Orders.FindAsync(orderId);
            if (order == null) return NotFound();

            var currentUserId = _userManager.GetUserId(User);
            bool isExporterForThisOrder = await _context.OrderDetails
                .AnyAsync(od => od.OrderId == orderId && od.Product.ExporterId == currentUserId);

            if (!isExporterForThisOrder && !User.IsInRole("Admin")) return Forbid();

            order.Status = status;
            _context.Update(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "تم تحديث حالة الطلب بنجاح.";
            return RedirectToAction("OrderDetails", new { id = orderId });
        }
    }
}
