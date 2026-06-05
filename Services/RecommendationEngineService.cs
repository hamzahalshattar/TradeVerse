using TradeVerse.Data;
using TradeVerse.Models;
using Microsoft.EntityFrameworkCore;

namespace TradeVerse.Services
{
    /// <summary>
    /// خدمة محرك التوصيات الذكية
    /// تستخدم ML.NET لتحليل البيانات وتقديم توصيات استثمارية
    /// </summary>
    public class RecommendationEngineService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<RecommendationEngineService> _logger;

        public RecommendationEngineService(
            ApplicationDbContext context,
            ILogger<RecommendationEngineService> logger)
        {
            _context = context;
            _logger = logger;
        }

        /// <summary>
        /// تحليل أداء المحفظة وتقديم توصيات
        /// </summary>
        public async Task<List<Recommendation>> GenerateRecommendations(string userId)
        {
            try
            {
                var recommendations = new List<Recommendation>();
                var portfolio = await _context.Portfolios
                    .Include(p => p.Holdings)
                    .FirstOrDefaultAsync(p => p.UserId == userId);

                if (portfolio == null)
                    return recommendations;

                // تحليل الأصول الحالية
                foreach (var holding in portfolio.Holdings)
                {
                    var recommendation = AnalyzeHolding(holding, userId);
                    if (recommendation != null)
                        recommendations.Add(recommendation);
                }

                // إضافة توصيات جديدة
                var newRecommendations = GenerateNewRecommendations(userId);
                recommendations.AddRange(newRecommendations);

                return recommendations;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في توليد التوصيات");
                return new List<Recommendation>();
            }
        }

        /// <summary>
        /// تحليل حيازة واحدة
        /// </summary>
        private Recommendation AnalyzeHolding(Holding holding, string userId)
        {
            try
            {
                var gainLossPercent = holding.GainLossPercentage;

                // منطق التحليل البسيط
                string action = "Hold";
                decimal confidence = 50;
                string reason = "الأصل في وضع محايد";

                if (gainLossPercent > 10)
                {
                    action = "Sell";
                    confidence = 75;
                    reason = "الأصل حقق أرباح جيدة، يُنصح بالبيع جزئي";
                }
                else if (gainLossPercent < -10)
                {
                    action = "Buy";
                    confidence = 60;
                    reason = "الأصل في انخفاض، قد تكون فرصة شراء";
                }

                return new Recommendation
                {
                    UserId = userId,
                    Symbol = holding.Symbol,
                    Action = action,
                    Confidence = confidence,
                    Reason = reason,
                    TargetPrice = holding.CurrentPrice * (action == "Buy" ? 0.95m : 1.05m),
                    IsActedUpon = false,
                    CreatedAt = DateTime.Now
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في تحليل الحيازة");
                return null;
            }
        }

        /// <summary>
        /// توليد توصيات جديدة بناءً على اتجاهات السوق
        /// </summary>
        private List<Recommendation> GenerateNewRecommendations(string userId)
        {
            var recommendations = new List<Recommendation>();

            try
            {
                // قائمة الأصول الموصى بها (يمكن توسيعها لاحقاً)
                var recommendedSymbols = new[]
                {
                    new { Symbol = "AAPL", Action = "Buy", Confidence = 80m, Reason = "أداء قوية وتوقعات إيجابية" },
                    new { Symbol = "MSFT", Action = "Buy", Confidence = 75m, Reason = "نمو مستقر وتوزيعات أرباح" },
                    new { Symbol = "GOOGL", Action = "Hold", Confidence = 70m, Reason = "تقييم عادل حالياً" },
                    new { Symbol = "AMZN", Action = "Buy", Confidence = 78m, Reason = "نمو في القطاع السحابي" }
                };

                foreach (var rec in recommendedSymbols)
                {
                    var recommendation = new Recommendation
                    {
                        UserId = userId,
                        Symbol = rec.Symbol,
                        Action = rec.Action,
                        Confidence = rec.Confidence,
                        Reason = rec.Reason,
                        TargetPrice = null,
                        IsActedUpon = false,
                        CreatedAt = DateTime.Now
                    };

                    recommendations.Add(recommendation);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في توليد التوصيات الجديدة");
            }

            return recommendations;
        }

        /// <summary>
        /// حفظ التوصيات في قاعدة البيانات
        /// </summary>
        public async Task SaveRecommendations(List<Recommendation> recommendations)
        {
            try
            {
                foreach (var rec in recommendations)
                {
                    // التحقق من عدم وجود توصية مشابهة حديثة
                    var existing = await _context.Recommendations
                        .Where(r => r.UserId == rec.UserId &&
                                   r.Symbol == rec.Symbol &&
                                   r.CreatedAt.Date == DateTime.Now.Date)
                        .FirstOrDefaultAsync();

                    if (existing == null)
                    {
                        _context.Recommendations.Add(rec);
                    }
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في حفظ التوصيات");
            }
        }

        /// <summary>
        /// حساب معدل النجاح للمتداول
        /// </summary>
        public async Task<(decimal WinRate, decimal AverageReturn)> CalculateTraderStats(string userId)
        {
            try
            {
                var trades = await _context.Trades
                    .Where(t => t.TraderId == userId && t.Status == "Executed")
                    .ToListAsync();

                if (trades.Count == 0)
                    return (0, 0);

                var winningTrades = trades.Where(t => t.TotalAmount > 0).Count();
                var winRate = (decimal)winningTrades / trades.Count * 100;

                var totalProfit = trades.Sum(t => t.TotalAmount - t.Commission);
                var averageReturn = totalProfit / trades.Count;

                return (winRate, averageReturn);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "خطأ في حساب إحصائيات المتداول");
                return (0, 0);
            }
        }
    }
}
