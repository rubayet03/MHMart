using MHMart.Models;
using MHMart.Models.Enums;

namespace MHMart.Services;

public record PlaceOrderRequest(
    string ShippingName,
    string ShippingPhone,
    string ShippingAddress,
    DeliveryZone DeliveryZone,
    string PaymentMethod = "CashOnDelivery");

public record PlaceOrderResult(
    bool Success,
    int? OrderId = null,
    string? ErrorMessage = null,
    string? TransactionId = null);

public sealed class PaymentFinalizationResult
{
    public bool Succeeded { get; init; }
    public int? OrderId { get; init; }
    public PaymentStatus FinalPaymentStatus { get; init; }
    public bool AlreadyProcessed { get; init; }
    public string? ErrorMessage { get; init; }
}

public interface IOrderService
{
    decimal CalculateDeliveryFee(DeliveryZone zone);
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, PlaceOrderRequest request);
    Task<List<Order>> GetUserOrdersAsync(string userId);
    Task<Order?> GetOrderForUserAsync(int orderId, string userId, bool isAdmin = false);
    Task<Order?> GetOrderByTransactionIdAsync(string transactionId);
    Task<PaymentFinalizationResult> FinalizeOnlinePaymentAsync(PaymentVerificationResult verification);
    Task<PagedResult<Order>> GetOrdersAsync(OrderStatus? status, string? orderIdQuery, int page = 1);
    Task<Order?> GetOrderDetailsAsync(int orderId);
    Task<ServiceResult> UpdateStatusAsync(int orderId, OrderStatus newStatus);
}
