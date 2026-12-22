using MHMart.Models.Enums;

namespace MHMart.Models;

public class Order
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTimeOffset OrderDate { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public string ShippingName { get; set; } = string.Empty;
    public string ShippingPhone { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public DeliveryZone DeliveryZone { get; set; }
    public decimal DeliveryFee { get; set; }
    public decimal SubTotal { get; set; }
    public decimal GrandTotal { get; set; }
    public string PaymentMethod { get; set; } = "CashOnDelivery";
    public PaymentStatus PaymentStatus { get; set; } = PaymentStatus.Unpaid;
    public string? TransactionId { get; set; }
    public string? GatewayReference { get; set; }
    public DateTimeOffset? PaidAt { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public uint Version { get; set; }
    public ApplicationUser User { get; set; } = null!;
    public ICollection<OrderItem> OrderItems { get; set; } = new List<OrderItem>();
}
