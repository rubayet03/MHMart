using System.Globalization;
using MHMart.Data;
using MHMart.Models;
using MHMart.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace MHMart.Services;

public class AnalyticsService : IAnalyticsService
{
    private static readonly TimeSpan BdOffset = TimeSpan.FromHours(6);

    private readonly ApplicationDbContext _db;

    public AnalyticsService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync()
    {
        int totalProducts = await _db.Products.CountAsync(p => p.IsActive);
        int totalOrders = await _db.Orders.CountAsync();
        int pendingOrders = await _db.Orders.CountAsync(o =>
            o.Status == OrderStatus.Pending &&
            (o.PaymentMethod == "CashOnDelivery" || o.PaymentStatus == PaymentStatus.Paid));
        decimal totalRevenue = await _db.Orders
            .Where(o => o.Status != OrderStatus.Cancelled &&
                        (o.PaymentMethod == "CashOnDelivery" || o.PaymentStatus == PaymentStatus.Paid))
            .SumAsync(o => (decimal?)o.GrandTotal) ?? 0m;

        return new DashboardSummaryDto(totalProducts, totalOrders, pendingOrders, totalRevenue);
    }

    public async Task<List<Order>> GetRecentOrdersAsync(int count = 5)
    {
        count = Math.Clamp(count, 1, 50);

        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .OrderByDescending(o => o.OrderDate)
            .Take(count)
            .ToListAsync();
    }

    public async Task<SalesChartDto?> GetSalesChartAsync(string? period)
    {
        string normalizedPeriod = string.IsNullOrWhiteSpace(period)
            ? "weekly"
            : period.Trim().ToLowerInvariant();

        DateTimeOffset nowBd = DateTimeOffset.UtcNow.ToOffset(BdOffset);

        int bucketCount;
        DateTimeOffset fromUtc;
        List<string> labels;
        Func<DateTimeOffset, int> getBucketIndex;

        switch (normalizedPeriod)
        {
            case "weekly":
            {
                bucketCount = 8;
                int daysSinceMonday = ((int)nowBd.DayOfWeek + 6) % 7;
                var currentMonday = new DateTimeOffset(nowBd.Date.AddDays(-daysSinceMonday), BdOffset);
                var startMonday = currentMonday.AddDays(-49);
                fromUtc = startMonday.ToUniversalTime();
                labels = Enumerable.Range(0, bucketCount)
                    .Select(i => startMonday.AddDays(i * 7).ToString("dd MMM", CultureInfo.InvariantCulture))
                    .ToList();
                getBucketIndex = local => (int)((local.Date - startMonday.Date).TotalDays / 7);
                break;
            }
            case "monthly":
            {
                bucketCount = 12;
                var currentMonthStart = new DateTimeOffset(new DateTime(nowBd.Year, nowBd.Month, 1), BdOffset);
                var startMonth = currentMonthStart.AddMonths(-11);
                fromUtc = startMonth.ToUniversalTime();
                labels = Enumerable.Range(0, bucketCount)
                    .Select(i => startMonth.AddMonths(i).ToString("MMM yyyy", CultureInfo.InvariantCulture))
                    .ToList();
                getBucketIndex = local => (local.Year - startMonth.Year) * 12 + (local.Month - startMonth.Month);
                break;
            }
            case "yearly":
            {
                bucketCount = 5;
                int startYear = nowBd.Year - 4;
                var startYearStart = new DateTimeOffset(new DateTime(startYear, 1, 1), BdOffset);
                fromUtc = startYearStart.ToUniversalTime();
                labels = Enumerable.Range(0, bucketCount)
                    .Select(i => (startYear + i).ToString(CultureInfo.InvariantCulture))
                    .ToList();
                getBucketIndex = local => local.Year - startYear;
                break;
            }
            default:
                return null;
        }

        var rows = await _db.Orders
            .AsNoTracking()
            .Where(o => o.OrderDate >= fromUtc &&
                        o.Status != OrderStatus.Cancelled &&
                        (o.PaymentMethod == "CashOnDelivery" || o.PaymentStatus == PaymentStatus.Paid))
            .Select(o => new { o.OrderDate, o.GrandTotal })
            .ToListAsync();

        var totals = Enumerable.Repeat(0m, bucketCount).ToList();
        var orderCounts = Enumerable.Repeat(0, bucketCount).ToList();

        foreach (var row in rows)
        {
            DateTimeOffset local = row.OrderDate.ToOffset(BdOffset);
            int idx = getBucketIndex(local);
            if (idx >= 0 && idx < bucketCount)
            {
                totals[idx] += row.GrandTotal;
                orderCounts[idx]++;
            }
        }

        return new SalesChartDto(normalizedPeriod, labels, totals, orderCounts);
    }
}
