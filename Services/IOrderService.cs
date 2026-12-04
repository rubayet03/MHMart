using MHMart.Models;
using MHMart.Models.Enums;

namespace MHMart.Services;

public record PlaceOrderRequest(
    string ShippingName,
    string ShippingPhone,
    string ShippingAddress,
    DeliveryZone DeliveryZone);

public record PlaceOrderResult(
    bool Success,
    int? OrderId = null,
    string? ErrorMessage = null);

public interface IOrderService
{
    decimal CalculateDeliveryFee(DeliveryZone zone);
    Task<PlaceOrderResult> PlaceOrderAsync(string userId, PlaceOrderRequest request);
    Task<List<Order>> GetUserOrdersAsync(string userId);
    Task<Order?> GetOrderForUserAsync(int orderId, string userId, bool isAdmin = false);
    Task<PagedResult<Order>> GetOrdersAsync(OrderStatus? status, string? orderIdQuery, int page = 1);
    Task<Order?> GetOrderDetailsAsync(int orderId);
    Task<ServiceResult> UpdateStatusAsync(int orderId, OrderStatus newStatus);
}
