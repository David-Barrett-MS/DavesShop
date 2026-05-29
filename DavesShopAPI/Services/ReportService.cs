using DavesShopAPI.Data;
using DavesShopAPI.Interfaces;
using DavesShopAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DavesShopAPI.Services
{
    public class ReportService : IReportService
    {
        private readonly ShopDbContext _context;

        public ReportService(ShopDbContext context)
        {
            _context = context;
        }

        public async Task<SalesReportSummary> GetSalesReportAsync(DateTime? fromDate, DateTime? toDate, string groupBy)
        {
            // Default to last 12 months if no dates provided
            DateTime startDate = fromDate ?? DateTime.UtcNow.AddMonths(-12);
            DateTime endDate = toDate ?? DateTime.UtcNow;

            // Validate groupBy parameter
            groupBy = groupBy?.ToLower() ?? "month";
            if (groupBy != "day" && groupBy != "month" && groupBy != "year")
            {
                groupBy = "month";
            }

            // Get completed orders within date range
            var orders = await _context.Orders
                .Where(o => o.Status != OrderStatus.Cart && o.CreatedAt >= startDate && o.CreatedAt <= endDate)
                .Include(o => o.OrderItems)
                .ToListAsync();

            // Group orders by period
            var groupedOrders = groupBy switch
            {
                "day" => orders.GroupBy(o => o.CreatedAt.ToString("yyyy-MM-dd")),
                "year" => orders.GroupBy(o => o.CreatedAt.ToString("yyyy")),
                _ => orders.GroupBy(o => o.CreatedAt.ToString("yyyy-MM")) // month
            };

            var periods = groupedOrders.Select(g => new SalesReportResponse
            {
                Period = g.Key,
                TotalOrders = g.Count(),
                TotalRevenue = g.Sum(o => o.TotalAmount),
                AverageOrderValue = g.Any() ? g.Average(o => o.TotalAmount) : 0,
                TotalItemsSold = g.Sum(o => o.OrderItems.Sum(oi => oi.Quantity))
            })
            .OrderBy(p => p.Period)
            .ToList();

            return new SalesReportSummary
            {
                Periods = periods,
                GrandTotalRevenue = periods.Sum(p => p.TotalRevenue),
                GrandTotalOrders = periods.Sum(p => p.TotalOrders),
                OverallAverageOrderValue = periods.Any() ? periods.Average(p => p.AverageOrderValue) : 0
            };
        }

        public async Task<List<TopProductResponse>> GetTopProductsAsync(int limit, string orderBy)
        {
            limit = Math.Max(1, Math.Min(limit, 100)); // Limit between 1 and 100
            orderBy = orderBy?.ToLower() ?? "totalsold";

            // Get all completed orders with items
            var productStats = await _context.OrderItems
                .Where(oi => oi.Order.Status != OrderStatus.Cart)
                .GroupBy(oi => new
                {
                    oi.ProductId,
                    oi.Product.Name
                })
                .Select(g => new TopProductResponse
                {
                    ProductId = g.Key.ProductId,
                    ProductName = g.Key.Name,
                    TotalQuantitySold = g.Sum(oi => oi.Quantity),
                    TotalRevenue = g.Sum(oi => oi.Subtotal),
                    OrderCount = g.Count(),
                    AveragePrice = g.Average(oi => oi.UnitPrice)
                })
                .ToListAsync();

            // Sort based on orderBy parameter
            var sortedProducts = orderBy switch
            {
                "revenue" => productStats.OrderByDescending(p => p.TotalRevenue),
                "orders" => productStats.OrderByDescending(p => p.OrderCount),
                _ => productStats.OrderByDescending(p => p.TotalQuantitySold) // totalsold
            };

            return sortedProducts.Take(limit).ToList();
        }

        public async Task<List<TopCustomerResponse>> GetTopCustomersAsync(int limit, string orderBy)
        {
            limit = Math.Max(1, Math.Min(limit, 100)); // Limit between 1 and 100
            orderBy = orderBy?.ToLower() ?? "totalordervalue";

            // Get customer statistics from completed orders
            var customerStats = await _context.Orders
                .Where(o => o.Status != OrderStatus.Cart)
                .GroupBy(o => new
                {
                    o.UserId,
                    o.User.Username,
                    o.User.Email
                })
                .Select(g => new TopCustomerResponse
                {
                    UserId = g.Key.UserId,
                    Username = g.Key.Username,
                    Email = g.Key.Email,
                    TotalOrders = g.Count(),
                    TotalSpent = g.Sum(o => o.TotalAmount),
                    AverageOrderValue = g.Average(o => o.TotalAmount),
                    LastOrderDate = g.Max(o => o.CreatedAt)
                })
                .ToListAsync();

            // Sort based on orderBy parameter
            var sortedCustomers = orderBy switch
            {
                "orders" => customerStats.OrderByDescending(c => c.TotalOrders),
                "averageorder" => customerStats.OrderByDescending(c => c.AverageOrderValue),
                _ => customerStats.OrderByDescending(c => c.TotalSpent) // totalordervalue
            };

            return sortedCustomers.Take(limit).ToList();
        }
    }
}
