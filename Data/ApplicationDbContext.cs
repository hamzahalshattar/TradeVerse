using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Models;

namespace TradeVerse.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // DbSets for all your models
        public DbSet<Product> Products { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Cart> Carts { get; set; }
        public DbSet<CartItem> CartItems { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<Review> Reviews { get; set; }
        public DbSet<ShippingCompany> ShippingCompanies { get; set; }
        public DbSet<Conversation> Conversations { get; set; }
        public DbSet<Message> Messages { get; set; }
        
        // Trading Platform DbSets
        public DbSet<Trade> Trades { get; set; }
        public DbSet<Portfolio> Portfolios { get; set; }
        public DbSet<Holding> Holdings { get; set; }
        public DbSet<Transaction> Transactions { get; set; }
        public DbSet<SocialTrader> SocialTraders { get; set; }
        public DbSet<Follower> Followers { get; set; }
        public DbSet<Recommendation> Recommendations { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder); // Keep this line for Identity

            // ==================================================
            // ===            *** التعديل الرئيسي ***           ===
            // ==================================================
            // عند حذف منتج، قم بحذف جميع السجلات المرتبطة به تلقائياً

            // 1. علاقة المنتج مع عناصر عربة التسوق
            modelBuilder.Entity<Product>()
                .HasMany(p => p.CartItems)
                .WithOne(ci => ci.Product)
                .HasForeignKey(ci => ci.ProductId)
                .OnDelete(DeleteBehavior.Cascade); // <-- السماح بالحذف المتتالي

            // 2. علاقة المنتج مع تفاصيل الطلبات
            modelBuilder.Entity<Product>()
                .HasMany(p => p.OrderDetails)
                .WithOne(od => od.Product)
                .HasForeignKey(od => od.ProductId)
                .OnDelete(DeleteBehavior.Cascade); // <-- السماح بالحذف المتتالي

            // 3. علاقة المنتج مع التقييمات
            modelBuilder.Entity<Product>()
                .HasMany(p => p.Reviews)
                .WithOne(r => r.Product)
                .HasForeignKey(r => r.ProductId)
                .OnDelete(DeleteBehavior.Cascade); // <-- السماح بالحذف المتتالي


            // --- الحفاظ على الإعدادات المخصصة الأخرى ---

            // علاقات المحادثات مع المستخدمين
            modelBuilder.Entity<Conversation>()
                .HasOne(c => c.Initiator)
                .WithMany()
                .HasForeignKey(c => c.InitiatorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Conversation>()
                .HasOne(c => c.Receiver)
                .WithMany()
                .HasForeignKey(c => c.ReceiverId)
                .OnDelete(DeleteBehavior.Restrict);

            // علاقة المستخدم مع شركة الشحن
            modelBuilder.Entity<ApplicationUser>()
                .HasOne(a => a.ShippingCompany)
                .WithOne(s => s.User)
                .HasForeignKey<ShippingCompany>(s => s.UserId);

            // ==================================================
            // ===      علاقات نموذج التداول الاجتماعي       ===
            // ==================================================

            // علاقة المحفظة مع المستخدم
            modelBuilder.Entity<Portfolio>()
                .HasOne(p => p.User)
                .WithMany()
                .HasForeignKey(p => p.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقة الحيازة مع المحفظة
            modelBuilder.Entity<Holding>()
                .HasOne(h => h.Portfolio)
                .WithMany(p => p.Holdings)
                .HasForeignKey(h => h.PortfolioId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقة المعاملة مع المحفظة
            modelBuilder.Entity<Transaction>()
                .HasOne(t => t.Portfolio)
                .WithMany(p => p.Transactions)
                .HasForeignKey(t => t.PortfolioId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقة التداول مع المستخدم
            modelBuilder.Entity<Trade>()
                .HasOne(t => t.Trader)
                .WithMany()
                .HasForeignKey(t => t.TraderId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقة المتداول الاجتماعي مع المستخدم
            modelBuilder.Entity<SocialTrader>()
                .HasOne(st => st.User)
                .WithMany()
                .HasForeignKey(st => st.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقة التوصية مع المستخدم
            modelBuilder.Entity<Recommendation>()
                .HasOne(r => r.User)
                .WithMany()
                .HasForeignKey(r => r.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // علاقات نموذج المتابعة (Follower)
            // علاقة المتابع مع المتداول الذي يتابعه
            modelBuilder.Entity<Follower>()
                .HasOne(f => f.FollowerTrader)
                .WithMany(st => st.Followers)
                .HasForeignKey(f => f.FollowerId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Follower_FollowerTrader");

            // علاقة المتابع مع المتداول الذي يتم متابعته
            modelBuilder.Entity<Follower>()
                .HasOne(f => f.FollowingTrader)
                .WithMany(st => st.Following)
                .HasForeignKey(f => f.FollowingId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("FK_Follower_FollowingTrader");
        }
    }
}
