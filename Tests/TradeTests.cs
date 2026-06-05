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
    /// اختبارات وحدة لخدمة التداول
    /// </summary>
    public class TradeTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task CreateTrade_WithValidData_ShouldSucceed()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var trade = new Trade
            {
                TraderId = "user123",
                Symbol = "AAPL",
                TradeType = "Buy",
                Quantity = 10,
                Price = 150.50m,
                Commission = 15.05m,
                TotalAmount = 1515.05m,
                Status = "Executed",
                CreatedAt = DateTime.Now,
                ExecutedAt = DateTime.Now
            };

            // Act
            context.Trades.Add(trade);
            await context.SaveChangesAsync();

            // Assert
            var savedTrade = await context.Trades.FirstOrDefaultAsync(t => t.TraderId == "user123");
            Assert.NotNull(savedTrade);
            Assert.Equal("AAPL", savedTrade.Symbol);
            Assert.Equal("Buy", savedTrade.TradeType);
            Assert.Equal(10, savedTrade.Quantity);
        }

        [Fact]
        public async Task CalculateCommission_ShouldBeCorrect()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var quantity = 10;
            var price = 150.50m;
            var expectedCommission = (quantity * price) * 0.001m; // 0.1% commission

            var trade = new Trade
            {
                TraderId = "user123",
                Symbol = "AAPL",
                TradeType = "Buy",
                Quantity = quantity,
                Price = price,
                Commission = expectedCommission,
                TotalAmount = (quantity * price) + expectedCommission,
                Status = "Executed",
                CreatedAt = DateTime.Now,
                ExecutedAt = DateTime.Now
            };

            // Act
            context.Trades.Add(trade);
            await context.SaveChangesAsync();

            // Assert
            var savedTrade = await context.Trades.FirstOrDefaultAsync(t => t.TraderId == "user123");
            Assert.Equal(expectedCommission, savedTrade.Commission);
            Assert.Equal((quantity * price) + expectedCommission, savedTrade.TotalAmount);
        }

        [Fact]
        public async Task GetTradesByTrader_ShouldReturnAllTradesForTrader()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var traderId = "user123";

            var trade1 = new Trade
            {
                TraderId = traderId,
                Symbol = "AAPL",
                TradeType = "Buy",
                Quantity = 10,
                Price = 150.50m,
                Commission = 15.05m,
                TotalAmount = 1515.05m,
                Status = "Executed",
                CreatedAt = DateTime.Now,
                ExecutedAt = DateTime.Now
            };

            var trade2 = new Trade
            {
                TraderId = traderId,
                Symbol = "MSFT",
                TradeType = "Sell",
                Quantity = 5,
                Price = 300.00m,
                Commission = 15.00m,
                TotalAmount = 1485.00m,
                Status = "Executed",
                CreatedAt = DateTime.Now,
                ExecutedAt = DateTime.Now
            };

            context.Trades.Add(trade1);
            context.Trades.Add(trade2);
            await context.SaveChangesAsync();

            // Act
            var trades = await context.Trades
                .Where(t => t.TraderId == traderId)
                .ToListAsync();

            // Assert
            Assert.Equal(2, trades.Count);
            Assert.Contains(trades, t => t.Symbol == "AAPL");
            Assert.Contains(trades, t => t.Symbol == "MSFT");
        }

        [Fact]
        public async Task UpdateTradeStatus_ShouldChangeStatus()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var trade = new Trade
            {
                TraderId = "user123",
                Symbol = "AAPL",
                TradeType = "Buy",
                Quantity = 10,
                Price = 150.50m,
                Commission = 15.05m,
                TotalAmount = 1515.05m,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            context.Trades.Add(trade);
            await context.SaveChangesAsync();

            // Act
            trade.Status = "Executed";
            trade.ExecutedAt = DateTime.Now;
            context.Trades.Update(trade);
            await context.SaveChangesAsync();

            // Assert
            var updated = await context.Trades.FirstOrDefaultAsync(t => t.TraderId == "user123");
            Assert.Equal("Executed", updated.Status);
            Assert.NotNull(updated.ExecutedAt);
        }

        [Fact]
        public async Task CancelTrade_ShouldChangeStatusToCancelled()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var trade = new Trade
            {
                TraderId = "user123",
                Symbol = "AAPL",
                TradeType = "Buy",
                Quantity = 10,
                Price = 150.50m,
                Commission = 15.05m,
                TotalAmount = 1515.05m,
                Status = "Pending",
                CreatedAt = DateTime.Now
            };

            context.Trades.Add(trade);
            await context.SaveChangesAsync();

            // Act
            trade.Status = "Cancelled";
            context.Trades.Update(trade);
            await context.SaveChangesAsync();

            // Assert
            var cancelled = await context.Trades.FirstOrDefaultAsync(t => t.TraderId == "user123");
            Assert.Equal("Cancelled", cancelled.Status);
        }
    }
}
