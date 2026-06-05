using System;
using System.Threading.Tasks;
using System.Linq;
using Xunit;
using Moq;
using Microsoft.EntityFrameworkCore;
using TradeVerse.Data;
using TradeVerse.Models;

namespace TradeVerse.Tests
{
    /// <summary>
    /// اختبارات وحدة لنظام التداول الاجتماعي
    /// </summary>
    public class SocialTradingTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task CreateSocialTrader_WithValidData_ShouldSucceed()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var trader = new SocialTrader
            {
                UserId = "user123",
                Bio = "متداول محترف",
                FollowersCount = 0,
                FollowingCount = 0,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            // Act
            context.SocialTraders.Add(trader);
            await context.SaveChangesAsync();

            // Assert
            var saved = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user123");
            Assert.NotNull(saved);
            Assert.Equal("user123", saved.UserId);
            Assert.Equal("متداول محترف", saved.Bio);
        }

        [Fact]
        public async Task FollowTrader_ShouldIncrementFollowersCount()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            
            var trader1 = new SocialTrader
            {
                UserId = "user1",
                Bio = "Trader 1 Bio",
                FollowersCount = 0,
                FollowingCount = 0,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            var trader2 = new SocialTrader
            {
                UserId = "user2",
                Bio = "Trader 2 Bio",
                FollowersCount = 0,
                FollowingCount = 0,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            context.SocialTraders.Add(trader1);
            context.SocialTraders.Add(trader2);
            await context.SaveChangesAsync();

            // Act
            var follower = new Follower
            {
                FollowerId = trader1.Id,
                FollowingId = trader2.Id,
                CreatedAt = DateTime.Now
            };

            trader1.FollowingCount++;
            trader2.FollowersCount++;

            context.Followers.Add(follower);
            context.SocialTraders.Update(trader1);
            context.SocialTraders.Update(trader2);
            await context.SaveChangesAsync();

            // Assert
            var updated1 = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user1");
            var updated2 = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user2");

            Assert.Equal(1, updated1.FollowingCount);
            Assert.Equal(1, updated2.FollowersCount);
        }

        [Fact]
        public async Task UnfollowTrader_ShouldDecrementFollowersCount()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            
            var trader1 = new SocialTrader
            {
                UserId = "user1",
                Bio = "Trader 1 Bio",
                FollowersCount = 0,
                FollowingCount = 1,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            var trader2 = new SocialTrader
            {
                UserId = "user2",
                Bio = "Trader 2 Bio",
                FollowersCount = 1,
                FollowingCount = 0,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            context.SocialTraders.Add(trader1);
            context.SocialTraders.Add(trader2);
            await context.SaveChangesAsync();

            var follower = new Follower
            {
                FollowerId = trader1.Id,
                FollowingId = trader2.Id,
                CreatedAt = DateTime.Now
            };
            context.Followers.Add(follower);
            await context.SaveChangesAsync();

            // Act
            trader1.FollowingCount--;
            trader2.FollowersCount--;

            context.Followers.Remove(follower);
            context.SocialTraders.Update(trader1);
            context.SocialTraders.Update(trader2);
            await context.SaveChangesAsync();

            // Assert
            var updated1 = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user1");
            var updated2 = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user2");

            Assert.Equal(0, updated1.FollowingCount);
            Assert.Equal(0, updated2.FollowersCount);
        }

        [Fact]
        public async Task GetTopTraders_ShouldReturnSortedByFollowers()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            
            var trader1 = new SocialTrader
            {
                UserId = "user1",
                Bio = "Trader 1 Bio",
                FollowersCount = 50,
                FollowingCount = 10,
                TotalTrades = 100,
                WinRate = 65,
                AverageReturn = 2.5m,
                IsVerified = true
            };

            var trader2 = new SocialTrader
            {
                UserId = "user2",
                Bio = "Trader 2 Bio",
                FollowersCount = 100,
                FollowingCount = 20,
                TotalTrades = 200,
                WinRate = 70,
                AverageReturn = 3.5m,
                IsVerified = true
            };

            var trader3 = new SocialTrader
            {
                UserId = "user3",
                Bio = "Trader 3 Bio",
                FollowersCount = 30,
                FollowingCount = 5,
                TotalTrades = 50,
                WinRate = 60,
                AverageReturn = 1.5m,
                IsVerified = false
            };

            context.SocialTraders.Add(trader1);
            context.SocialTraders.Add(trader2);
            context.SocialTraders.Add(trader3);
            await context.SaveChangesAsync();

            // Act
            var topTraders = await context.SocialTraders
                .OrderByDescending(st => st.FollowersCount)
                .Take(3)
                .ToListAsync();

            // Assert
            Assert.Equal(3, topTraders.Count);
            Assert.Equal(100, topTraders[0].FollowersCount);
            Assert.Equal(50, topTraders[1].FollowersCount);
            Assert.Equal(30, topTraders[2].FollowersCount);
        }

        [Fact]
        public async Task UpdateTraderBio_ShouldChangeDescription()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var trader = new SocialTrader
            {
                UserId = "user123",
                Bio = "متداول جديد",
                FollowersCount = 0,
                FollowingCount = 0,
                TotalTrades = 0,
                WinRate = 0,
                AverageReturn = 0,
                IsVerified = false
            };

            context.SocialTraders.Add(trader);
            await context.SaveChangesAsync();

            // Act
            trader.Bio = "متداول محترف مع خبرة 5 سنوات";
            context.SocialTraders.Update(trader);
            await context.SaveChangesAsync();

            // Assert
            var updated = await context.SocialTraders.FirstOrDefaultAsync(st => st.UserId == "user123");
            Assert.Equal("متداول محترف مع خبرة 5 سنوات", updated.Bio);
        }
    }
}
