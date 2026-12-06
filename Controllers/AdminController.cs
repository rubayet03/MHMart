using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private static readonly TimeSpan BdOffset = TimeSpan.FromHours(6);
    private static readonly HashSet<string> AllowedPeriods = new(StringComparer.Ordinal)
    {
        "weekly",
        "monthly",
        "yearly"
    };

    private readonly IAnalyticsService _analyticsService;

    public AdminController(IAnalyticsService analyticsService)
    {
        _analyticsService = analyticsService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var summary = await _analyticsService.GetSummaryAsync();
        var recentOrders = await _analyticsService.GetRecentOrdersAsync(5);

        var viewModel = new AdminDashboardViewModel
        {
            TotalProducts = summary.TotalProducts,
            TotalOrders = summary.TotalOrders,
            PendingOrders = summary.PendingOrders,
            TotalRevenue = summary.TotalRevenue,
            RecentOrders = recentOrders
                .Select(order => new AdminRecentOrderItemViewModel
                {
                    OrderId = order.Id,
                    CustomerName = !string.IsNullOrWhiteSpace(order.User?.FullName)
                        ? order.User.FullName
                        : order.ShippingName,
                    OrderDateUtc6 = order.OrderDate.ToOffset(BdOffset),
                    Status = order.Status,
                    GrandTotal = order.GrandTotal
                })
                .ToList()
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> GetSalesData(string? period)
    {
        string normalizedPeriod = string.IsNullOrWhiteSpace(period)
            ? "weekly"
            : period.Trim().ToLowerInvariant();

        if (!AllowedPeriods.Contains(normalizedPeriod))
        {
            return BadRequest(new { error = "Invalid period. Allowed values: weekly, monthly, yearly." });
        }

        var chartData = await _analyticsService.GetSalesChartAsync(normalizedPeriod);
        if (chartData is null)
        {
            return BadRequest(new { error = "Invalid period. Allowed values: weekly, monthly, yearly." });
        }

        return Json(new
        {
            period = chartData.Period,
            labels = chartData.Labels,
            totals = chartData.Totals,
            orderCounts = chartData.OrderCounts
        });
    }
}
