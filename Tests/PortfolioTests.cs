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
    /// اختبارات وحدة لخدمة المحفظة
    /// </summary>
    public class PortfolioTests
    {
        private ApplicationDbContext GetInMemoryDbContext()
        {
            var options = new DbContextOptionsBuilder<ApplicationDbContext>()
                .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
                .Options;

            return new ApplicationDbContext(options);
        }

        [Fact]
        public async Task CreatePortfolio_WithValidData_ShouldSucceed()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var portfolio = new Portfolio
            {
                UserId = "user123",
                TotalBalance = 100000,
                AvailableBalance = 100000,
                InvestedAmount = 0,
                TotalGainLoss = 0,
                PerformancePercentage = 0
            };

            // Act
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            // Assert
            var savedPortfolio = await context.Portfolios.FirstOrDefaultAsync(p => p.UserId == "user123");
            Assert.NotNull(savedPortfolio);
            Assert.Equal("user123", savedPortfolio.UserId);
            Assert.Equal(100000, savedPortfolio.TotalBalance);
        }

        [Fact]
        public async Task UpdatePortfolioBalance_ShouldCalculateCorrectly()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var portfolio = new Portfolio
            {
                UserId = "user123",
                TotalBalance = 100000,
                AvailableBalance = 100000,
                InvestedAmount = 0,
                TotalGainLoss = 0,
                PerformancePercentage = 0
            };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            // Act
            portfolio.TotalBalance = 105000;
            portfolio.TotalGainLoss = 5000;
            portfolio.PerformancePercentage = 5;
            context.Portfolios.Update(portfolio);
            await context.SaveChangesAsync();

            // Assert
            var updated = await context.Portfolios.FirstOrDefaultAsync(p => p.UserId == "user123");
            Assert.Equal(105000, updated.TotalBalance);
            Assert.Equal(5000, updated.TotalGainLoss);
            Assert.Equal(5, updated.PerformancePercentage);
        }

        [Fact]
        public async Task GetPortfolioWithHoldings_ShouldReturnAllHoldings()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var portfolio = new Portfolio
            {
                UserId = "user123",
                TotalBalance = 100000,
                AvailableBalance = 50000,
                InvestedAmount = 50000,
                TotalGainLoss = 0,
                PerformancePercentage = 0
            };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var holding1 = new Holding
            {
                PortfolioId = portfolio.Id,
                Symbol = "AAPL",
                Quantity = 10,
                AverageCost = 150,
                CurrentPrice = 160,
                TotalValue = 1600,
                GainLoss = 100,
                GainLossPercentage = 6.67m
            };

            var holding2 = new Holding
            {
                PortfolioId = portfolio.Id,
                Symbol = "MSFT",
                Quantity = 5,
                AverageCost = 300,
                CurrentPrice = 310,
                TotalValue = 1550,
                GainLoss = 50,
                GainLossPercentage = 3.33m
            };

            context.Holdings.Add(holding1);
            context.Holdings.Add(holding2);
            await context.SaveChangesAsync();

            // Act
            var portfolioWithHoldings = await context.Portfolios
                .Include(p => p.Holdings)
                .FirstOrDefaultAsync(p => p.UserId == "user123");

            // Assert
            Assert.NotNull(portfolioWithHoldings);
            Assert.Equal(2, portfolioWithHoldings.Holdings.Count);
            Assert.Contains(portfolioWithHoldings.Holdings, h => h.Symbol == "AAPL");
            Assert.Contains(portfolioWithHoldings.Holdings, h => h.Symbol == "MSFT");
        }

        [Fact]
        public async Task DeletePortfolio_ShouldCascadeDeleteHoldings()
        {
            // Arrange
            var context = GetInMemoryDbContext();
            var portfolio = new Portfolio
            {
                UserId = "user123",
                TotalBalance = 100000,
                AvailableBalance = 100000,
                InvestedAmount = 0,
                TotalGainLoss = 0,
                PerformancePercentage = 0
            };
            context.Portfolios.Add(portfolio);
            await context.SaveChangesAsync();

            var holding = new Holding
            {
                PortfolioId = portfolio.Id,
                Symbol = "AAPL",
                Quantity = 10,
                AverageCost = 150,
                CurrentPrice = 160,
                TotalValue = 1600,
                GainLoss = 100,
                GainLossPercentage = 6.67m
            };
            context.Holdings.Add(holding);
            await context.SaveChangesAsync();

            // Act
            context.Portfolios.Remove(portfolio);
            await context.SaveChangesAsync();

            // Assert
            var deletedPortfolio = await context.Portfolios.FirstOrDefaultAsync(p => p.UserId == "user123");
            var deletedHoldings = await context.Holdings.Where(h => h.PortfolioId == portfolio.Id).ToListAsync();

            Assert.Null(deletedPortfolio);
            Assert.Empty(deletedHoldings);
        }
    }
}
