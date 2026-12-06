using MHMart.Models.Enums;

namespace MHMart.ViewModels;

public class OrderConfirmationItemViewModel
{
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public class OrderConfirmationViewModel
{
    public int OrderId { get; set; }
    public string FormattedOrderId => $"MH-{OrderId:D6}";
    public DateTimeOffset OrderDateBdt { get; set; }
    public OrderStatus Status { get; set; }
    public string ShippingName { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public DeliveryZone DeliveryZone { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public decimal SubTotal { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal GrandTotal { get; set; }
    public IReadOnlyList<OrderConfirmationItemViewModel> Items { get; set; } = Array.Empty<OrderConfirmationItemViewModel>();
}
