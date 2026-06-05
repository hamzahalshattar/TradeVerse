using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    [Authorize]
    public class TradingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<TradingController> _logger;

        public TradingController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<TradingController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// عرض لوحة التحكم الرئيسية للتداول
        /// </summary>
        public async Task<IActionResult> Dashboard()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return RedirectToAction("Login", "Account");

                var portfolio = await _context.Portfolios
                    .Include(p => p.Holdings)
                    .Include(p => p.Transactions)
                    .FirstOrDefaultAsync(p => p.UserId == user.Id);

                if (portfolio == null)
                {
                    // إنشاء محفظة جديدة للمستخدم
                    portfolio = new Portfolio
                    {
                        UserId = user.Id,
                        TotalBalance = 100000,
                        AvailableBalance = 100000,
                        InvestedAmount = 0,
                        TotalGainLoss = 0,
                        PerformancePercentage = 0
                    };
                    _context.Portfolios.Add(portfolio);
                    await _context.SaveChangesAsync();
                }

                return View(portfolio);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل لوحة التحكم");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض قائمة الأصول المملوكة
        /// </summary>
        public async Task<IActionResult> Holdings()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var portfolio = await _context.Portfolios
                    .Include(p => p.Holdings)
                    .FirstOrDefaultAsync(p => p.UserId == user.Id);

                if (portfolio == null)
                    return NotFound();

                return View(portfolio.Holdings);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل الأصول");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض نموذج إضافة تداول جديد
        /// </summary>
        public IActionResult CreateTrade()
        {
            return View();
        }

        /// <summary>
        /// حفظ تداول جديد
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateTrade(Trade trade)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                    return RedirectToAction("Login", "Account");

                if (!ModelState.IsValid)
                    return View(trade);

                trade.TraderId = user.Id;
                trade.CreatedAt = DateTime.Now;
                trade.Status = "Executed";
                trade.ExecutedAt = DateTime.Now;

                // حساب العمولة والمبلغ الإجمالي
                trade.Commission = trade.Quantity * trade.Price * 0.001m; // 0.1% عمولة
                trade.TotalAmount = (trade.Quantity * trade.Price) + trade.Commission;

                _context.Trades.Add(trade);
                await _context.SaveChangesAsync();

                TempData["Success"] = "تم تنفيذ التداول بنجاح";
                return RedirectToAction(nameof(Dashboard));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في إنشاء التداول");
                ModelState.AddModelError("", "حدث خطأ أثناء إنشاء التداول");
                return View(trade);
            }
        }

        /// <summary>
        /// عرض سجل التداولات
        /// </summary>
        public async Task<IActionResult> TradeHistory()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var trades = await _context.Trades
                    .Where(t => t.TraderId == user.Id)
                    .OrderByDescending(t => t.CreatedAt)
                    .ToListAsync();

                return View(trades);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل سجل التداولات");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض التوصيات الذكية
        /// </summary>
        public async Task<IActionResult> Recommendations()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var recommendations = await _context.Recommendations
                    .Where(r => r.UserId == user.Id)
                    .OrderByDescending(r => r.CreatedAt)
                    .Take(10)
                    .ToListAsync();

                return View(recommendations);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل التوصيات");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض الملف الاجتماعي للمتداول
        /// </summary>
        public async Task<IActionResult> SocialProfile(string userId = null)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (string.IsNullOrEmpty(userId))
                    userId = user.Id;

                var socialTrader = await _context.SocialTraders
                    .Include(st => st.Followers)
                    .Include(st => st.Following)
                    .FirstOrDefaultAsync(st => st.UserId == userId);

                if (socialTrader == null)
                {
                    // إنشاء ملف اجتماعي جديد
                    socialTrader = new SocialTrader
                    {
                        UserId = userId,
                        FollowersCount = 0,
                        FollowingCount = 0,
                        TotalTrades = 0,
                        WinRate = 0,
                        AverageReturn = 0,
                        IsVerified = false
                    };
                    _context.SocialTraders.Add(socialTrader);
                    await _context.SaveChangesAsync();
                }

                return View(socialTrader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل الملف الاجتماعي");
                return View("Error");
            }
        }

        /// <summary>
        /// إيداع أموال في المحفظة
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Deposit(decimal amount)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var portfolio = await _context.Portfolios
                    .FirstOrDefaultAsync(p => p.UserId == user.Id);

                if (portfolio == null)
                    return NotFound();

                if (amount <= 0)
                {
                    ModelState.AddModelError("", "يجب أن يكون المبلغ أكبر من صفر");
                    return RedirectToAction(nameof(Dashboard));
                }

                // إضافة المعاملة
                var transaction = new Transaction
                {
                    PortfolioId = portfolio.Id,
                    TransactionType = "Deposit",
                    Amount = amount,
                    Status = "Completed",
                    PaymentMethod = "Credit Card",
                    Description = $"إيداع {amount}",
                    CreatedAt = DateTime.Now
                };

                portfolio.TotalBalance += amount;
                portfolio.AvailableBalance += amount;
                portfolio.UpdatedAt = DateTime.Now;

                _context.Transactions.Add(transaction);
                _context.Portfolios.Update(portfolio);
                await _context.SaveChangesAsync();

                TempData["Success"] = $"تم إيداع {amount} بنجاح";
                return RedirectToAction(nameof(Dashboard));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في الإيداع");
                TempData["Error"] = "حدث خطأ أثناء الإيداع";
                return RedirectToAction(nameof(Dashboard));
            }
        }
    }
}
