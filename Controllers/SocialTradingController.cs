using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Controllers
{
    [Authorize]
    public class SocialTradingController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<SocialTradingController> _logger;

        public SocialTradingController(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager,
            ILogger<SocialTradingController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        /// <summary>
        /// عرض قائمة المتداولين الأعلى أداءً (Leaderboard)
        /// </summary>
        public async Task<IActionResult> Leaderboard()
        {
            try
            {
                var topTraders = await _context.SocialTraders
                    .OrderByDescending(st => st.FollowersCount)
                    .ThenByDescending(st => st.AverageReturn)
                    .Take(20)
                    .ToListAsync();

                return View(topTraders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل قائمة المتداولين");
                return View("Error");
            }
        }

        /// <summary>
        /// متابعة متداول آخر
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FollowTrader(int traderId)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var currentTrader = await _context.SocialTraders
                    .FirstOrDefaultAsync(st => st.UserId == user.Id);

                var targetTrader = await _context.SocialTraders
                    .FirstOrDefaultAsync(st => st.Id == traderId);

                if (currentTrader == null || targetTrader == null)
                    return NotFound();

                // التحقق من عدم متابعة نفسه
                if (currentTrader.Id == targetTrader.Id)
                {
                    TempData["Error"] = "لا يمكنك متابعة نفسك";
                    return RedirectToAction(nameof(Leaderboard));
                }

                // التحقق من عدم المتابعة مسبقاً
                var existingFollow = await _context.Followers
                    .FirstOrDefaultAsync(f => f.FollowerId == currentTrader.Id && f.FollowingId == targetTrader.Id);

                if (existingFollow != null)
                {
                    TempData["Error"] = "أنت تتابع هذا المتداول بالفعل";
                    return RedirectToAction(nameof(Leaderboard));
                }

                var follower = new Follower
                {
                    FollowerId = currentTrader.Id,
                    FollowingId = targetTrader.Id,
                    CreatedAt = DateTime.Now
                };

                currentTrader.FollowingCount++;
                targetTrader.FollowersCount++;

                _context.Followers.Add(follower);
                _context.SocialTraders.Update(currentTrader);
                _context.SocialTraders.Update(targetTrader);
                await _context.SaveChangesAsync();

                TempData["Success"] = "تم متابعة المتداول بنجاح";
                return RedirectToAction(nameof(Leaderboard));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في متابعة المتداول");
                TempData["Error"] = "حدث خطأ أثناء متابعة المتداول";
                return RedirectToAction(nameof(Leaderboard));
            }
        }

        /// <summary>
        /// إلغاء متابعة متداول
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UnfollowTrader(int traderId)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var currentTrader = await _context.SocialTraders
                    .FirstOrDefaultAsync(st => st.UserId == user.Id);

                var targetTrader = await _context.SocialTraders
                    .FirstOrDefaultAsync(st => st.Id == traderId);

                if (currentTrader == null || targetTrader == null)
                    return NotFound();

                var follower = await _context.Followers
                    .FirstOrDefaultAsync(f => f.FollowerId == currentTrader.Id && f.FollowingId == targetTrader.Id);

                if (follower == null)
                {
                    TempData["Error"] = "أنت لا تتابع هذا المتداول";
                    return RedirectToAction(nameof(Leaderboard));
                }

                currentTrader.FollowingCount--;
                targetTrader.FollowersCount--;

                _context.Followers.Remove(follower);
                _context.SocialTraders.Update(currentTrader);
                _context.SocialTraders.Update(targetTrader);
                await _context.SaveChangesAsync();

                TempData["Success"] = "تم إلغاء متابعة المتداول بنجاح";
                return RedirectToAction(nameof(Leaderboard));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في إلغاء متابعة المتداول");
                TempData["Error"] = "حدث خطأ أثناء إلغاء المتابعة";
                return RedirectToAction(nameof(Leaderboard));
            }
        }

        /// <summary>
        /// عرض المتداولين الذين أتابعهم
        /// </summary>
        public async Task<IActionResult> Following()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var currentTrader = await _context.SocialTraders
                    .Include(st => st.Following)
                    .FirstOrDefaultAsync(st => st.UserId == user.Id);

                if (currentTrader == null)
                    return NotFound();

                var followingTraders = await _context.SocialTraders
                    .Where(st => currentTrader.Following.Select(f => f.FollowingId).Contains(st.Id))
                    .ToListAsync();

                return View(followingTraders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل قائمة المتابعين");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض متابعيك
        /// </summary>
        public async Task<IActionResult> Followers()
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var currentTrader = await _context.SocialTraders
                    .Include(st => st.Followers)
                    .FirstOrDefaultAsync(st => st.UserId == user.Id);

                if (currentTrader == null)
                    return NotFound();

                var followerTraders = await _context.SocialTraders
                    .Where(st => currentTrader.Followers.Select(f => f.FollowerId).Contains(st.Id))
                    .ToListAsync();

                return View(followerTraders);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل قائمة المتابعين");
                return View("Error");
            }
        }

        /// <summary>
        /// عرض تفاصيل ملف المتداول
        /// </summary>
        public async Task<IActionResult> TraderProfile(int traderId)
        {
            try
            {
                var trader = await _context.SocialTraders
                    .Include(st => st.User)
                    .FirstOrDefaultAsync(st => st.Id == traderId);

                if (trader == null)
                    return NotFound();

                var trades = await _context.Trades
                    .Where(t => t.TraderId == trader.UserId)
                    .OrderByDescending(t => t.CreatedAt)
                    .Take(10)
                    .ToListAsync();

                ViewBag.Trades = trades;
                return View(trader);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحميل ملف المتداول");
                return View("Error");
            }
        }

        /// <summary>
        /// تحديث الملف الاجتماعي
        /// </summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(int traderId, string bio)
        {
            try
            {
                var user = await _userManager.GetUserAsync(User);
                var trader = await _context.SocialTraders
                    .FirstOrDefaultAsync(st => st.Id == traderId && st.UserId == user.Id);

                if (trader == null)
                    return Forbid();

                trader.Bio = bio;
                trader.UpdatedAt = DateTime.Now;

                _context.SocialTraders.Update(trader);
                await _context.SaveChangesAsync();

                TempData["Success"] = "تم تحديث الملف بنجاح";
                return RedirectToAction(nameof(TraderProfile), new { traderId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحديث الملف");
                TempData["Error"] = "حدث خطأ أثناء تحديث الملف";
                return RedirectToAction(nameof(TraderProfile), new { traderId });
            }
        }
    }
}
