using MHMart.Models.Enums;

namespace MHMart.ViewModels;

public class AdminOrderListItemViewModel
{
    public int Id { get; set; }
    public string OrderNumber => $"MH-{Id:D6}";
    public string CustomerName { get; set; } = string.Empty;
    public DateTimeOffset OrderDateUtc6 { get; set; }
    public DeliveryZone DeliveryZone { get; set; }
    public decimal GrandTotal { get; set; }
    public OrderStatus Status { get; set; }
}

public class AdminOrderListViewModel
{
    public IReadOnlyList<AdminOrderListItemViewModel> Orders { get; set; } = [];
    public OrderStatus? SelectedStatus { get; set; }
    public string? OrderSearch { get; set; }
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
}

public class AdminOrderDetailItemViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal { get; set; }
}

public class AdminOrderDetailsViewModel
{
    public int Id { get; set; }
    public string OrderNumber => $"MH-{Id:D6}";
    public DateTimeOffset OrderDateUtc6 { get; set; }
    public DateTimeOffset? UpdatedAtUtc6 { get; set; }
    public OrderStatus Status { get; set; }
    public IReadOnlyList<OrderStatus> AllowedNextStatuses { get; set; } = [];
    public bool IsTerminal => AllowedNextStatuses.Count == 0;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string ShippingName { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public DeliveryZone DeliveryZone { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
    public IReadOnlyList<AdminOrderDetailItemViewModel> Items { get; set; } = [];
}
