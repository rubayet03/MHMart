using MHMart.Models.Enums;

namespace MHMart.ViewModels;

public class AdminRecentOrderItemViewModel
{
    public int OrderId { get; set; }
    public string OrderNumber => $"MH-{OrderId:D6}";
    public string CustomerName { get; set; } = string.Empty;
    public DateTimeOffset OrderDateUtc6 { get; set; }
    public OrderStatus Status { get; set; }
    public decimal GrandTotal { get; set; }
}

public class AdminDashboardViewModel
{
    public int TotalProducts { get; set; }
    public int TotalOrders { get; set; }
    public int PendingOrders { get; set; }
    public decimal TotalRevenue { get; set; }
    public IReadOnlyList<AdminRecentOrderItemViewModel> RecentOrders { get; set; } = [];
}
