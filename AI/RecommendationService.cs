using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.AI
{
    public class ProductCoPurchase
    {
        [KeyType(count: 10000)]
        public uint ProductId { get; set; }

        [KeyType(count: 10000)]
        public uint CoPurchaseProductId { get; set; }

        public float Label { get; set; }
    }

    public class CoPurchasePrediction
    {
        public float Score { get; set; }
    }

    public class RecommendationService
    {
        private static readonly MLContext _mlContext = new MLContext();
        private static ITransformer? _model;
        private readonly IServiceProvider _serviceProvider;

        // تقليل الحد الأدنى جداً لضمان ظهور أي نتيجة في مرحلة الاختبار
        private const float MinimumScoreThreshold = 0.001f;

        public RecommendationService(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public void TrainModel()
        {
            Console.WriteLine("\n[AI-DEBUG] === Starting Training Process ===");

            using var scope = _serviceProvider.CreateScope();
            var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

            // 1. جلب كافة تفاصيل الطلبات التي حالتها Delivered
            // استخدمنا ToList() مبكراً لضمان أن الاستعلام ينفذ ويجلب البيانات الحالية من القاعدة
            var allDeliveredDetails = dbContext.OrderDetails
                .Include(od => od.Order)
                .Where(od => od.Order.Status == OrderStatus.Delivered)
                .AsNoTracking()
                .ToList();

            Console.WriteLine($"[AI-DEBUG] Total Delivered OrderDetails found: {allDeliveredDetails.Count}");

            // 2. تجميع المنتجات حسب رقم الطلب
            var validOrderGroups = allDeliveredDetails
                .GroupBy(od => od.OrderId)
                .Where(g => g.Count() >= 2)
                .Select(g => g.Select(od => od.ProductId).Distinct().ToList()) // Distinct لمنع تكرار نفس المنتج في نفس الطلب
                .ToList();

            Console.WriteLine($"[AI-DEBUG] Orders with 2+ distinct products: {validOrderGroups.Count}");

            if (validOrderGroups.Count < 1)
            {
                Console.WriteLine("[AI-DEBUG] ABORTING: No orders found with at least 2 different products.");
                _model = null;
                return;
            }

            // 3. إنشاء بيانات التدريب
            var trainingData = new List<ProductCoPurchase>();
            foreach (var group in validOrderGroups)
            {
                for (int i = 0; i < group.Count; i++)
                {
                    for (int j = i + 1; j < group.Count; j++)
                    {
                        trainingData.Add(new ProductCoPurchase { ProductId = (uint)group[i], CoPurchaseProductId = (uint)group[j], Label = 1 });
                        trainingData.Add(new ProductCoPurchase { ProductId = (uint)group[j], CoPurchaseProductId = (uint)group[i], Label = 1 });
                    }
                }
            }

            Console.WriteLine($"[AI-DEBUG] Training pairs created: {trainingData.Count}");

            // 4. تدريب النموذج
            var dataView = _mlContext.Data.LoadFromEnumerable(trainingData);
            var options = new MatrixFactorizationTrainer.Options
            {
                MatrixColumnIndexColumnName = nameof(ProductCoPurchase.ProductId),
                MatrixRowIndexColumnName = nameof(ProductCoPurchase.CoPurchaseProductId),
                LabelColumnName = nameof(ProductCoPurchase.Label),
                LossFunction = MatrixFactorizationTrainer.LossFunctionType.SquareLossOneClass,
                NumberOfIterations = 200, // زيادة عدد المحاولات لتحسين الدقة
                Quiet = true,
                Alpha = 0.01,
                Lambda = 0.01
            };

            var pipeline = _mlContext.Recommendation().Trainers.MatrixFactorization(options);
            _model = pipeline.Fit(dataView);

            Console.WriteLine("[AI-DEBUG] === Training Completed Successfully ===\n");
        }

        public List<int> GetRecommendations(int productId, int count)
        {
            if (_model == null)
            {
                Console.WriteLine($"[AI-DEBUG] Recommendation failed: Model is null for Product {productId}");
                return new List<int>();
            }

            var predictionEngine = _mlContext.Model.CreatePredictionEngine<ProductCoPurchase, CoPurchasePrediction>(_model);

            List<int> allOtherProductIds;
            using (var scope = _serviceProvider.CreateScope())
            {
                var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                allOtherProductIds = dbContext.Products
                    .AsNoTracking()
                    .Where(p => p.Id != productId && p.IsAvailable)
                    .Select(p => p.Id)
                    .ToList();
            }

            var recommendations = allOtherProductIds
                .Select(otherId => {
                    var prediction = predictionEngine.Predict(new ProductCoPurchase
                    {
                        ProductId = (uint)productId,
                        CoPurchaseProductId = (uint)otherId
                    });
                    return new { Id = otherId, Score = prediction.Score };
                })
                .Where(p => !float.IsNaN(p.Score) && p.Score > MinimumScoreThreshold)
                .OrderByDescending(p => p.Score)
                .Take(count)
                .Select(p => p.Id)
                .ToList();

            Console.WriteLine($"[AI-DEBUG] Product {productId}: Found {recommendations.Count} recommendations.");
            return recommendations;
        }
    }
}
