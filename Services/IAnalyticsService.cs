using MHMart.Models;

namespace MHMart.Services;

public record DashboardSummaryDto(
    int TotalProducts,
    int TotalOrders,
    int PendingOrders,
    decimal TotalRevenue);

public record SalesChartDto(
    string Period,
    List<string> Labels,
    List<decimal> Totals,
    List<int> OrderCounts);

public interface IAnalyticsService
{
    Task<DashboardSummaryDto> GetSummaryAsync();
    Task<List<Order>> GetRecentOrdersAsync(int count = 5);
    Task<SalesChartDto?> GetSalesChartAsync(string? period);
}
