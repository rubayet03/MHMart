using MHMart.Data;
using MHMart.Models;
using MHMart.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace MHMart.Services;

public class OrderService : IOrderService
{
    private readonly ApplicationDbContext _db;
    private readonly ICartService _cartService;
    private readonly IConfiguration _config;

    public OrderService(
        ApplicationDbContext db,
        ICartService cartService,
        IConfiguration config)
    {
        _db = db;
        _cartService = cartService;
        _config = config;
    }

    public decimal CalculateDeliveryFee(DeliveryZone zone) => zone switch
    {
        DeliveryZone.InsideDhaka => _config.GetValue("DeliveryFees:InsideDhaka", 60m),
        DeliveryZone.OutsideDhaka => _config.GetValue("DeliveryFees:OutsideDhaka", 120m),
        _ => _config.GetValue("DeliveryFees:OutsideDhaka", 120m)
    };

    public async Task<PlaceOrderResult> PlaceOrderAsync(string userId, PlaceOrderRequest request)
    {
        if (request is null)
        {
            return new PlaceOrderResult(false, ErrorMessage: "Shipping details are required.");
        }

        string shippingName = request.ShippingName?.Trim() ?? string.Empty;
        string shippingPhone = request.ShippingPhone?.Trim() ?? string.Empty;
        string shippingAddress = request.ShippingAddress?.Trim() ?? string.Empty;

        if (string.IsNullOrEmpty(shippingName))
            return new PlaceOrderResult(false, ErrorMessage: "Shipping name is required.");
        if (shippingName.Length > 100)
            return new PlaceOrderResult(false, ErrorMessage: "Shipping name must be 100 characters or fewer.");
        if (string.IsNullOrEmpty(shippingPhone))
            return new PlaceOrderResult(false, ErrorMessage: "Shipping phone is required.");
        if (shippingPhone.Length > 20)
            return new PlaceOrderResult(false, ErrorMessage: "Shipping phone must be 20 characters or fewer.");
        if (string.IsNullOrEmpty(shippingAddress))
            return new PlaceOrderResult(false, ErrorMessage: "Shipping address is required.");
        if (shippingAddress.Length > 300)
            return new PlaceOrderResult(false, ErrorMessage: "Shipping address must be 300 characters or fewer.");

        var cart = await _cartService.GetCartAsync();
        if (cart.IsEmpty)
        {
            return new PlaceOrderResult(false, ErrorMessage: "Your cart is empty.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        var productIds = cart.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _db.Products
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        decimal subTotal = 0m;

        foreach (var item in cart.Items)
        {
            if (!products.TryGetValue(item.ProductId, out var product) || !product.IsActive)
            {
                await tx.RollbackAsync();
                return new PlaceOrderResult(
                    false,
                    ErrorMessage: $"\"{item.ProductName}\" is no longer available.");
            }

            if (item.Quantity > product.StockQuantity)
            {
                await tx.RollbackAsync();
                return new PlaceOrderResult(
                    false,
                    ErrorMessage: $"Insufficient stock for \"{product.Name}\" (only {product.StockQuantity} available).");
            }

            subTotal += product.Price * item.Quantity;
        }

        decimal deliveryFee = CalculateDeliveryFee(request.DeliveryZone);
        decimal grandTotal = subTotal + deliveryFee;

        var order = new Order
        {
            UserId = userId,
            OrderDate = DateTimeOffset.UtcNow,
            Status = OrderStatus.Pending,
            ShippingName = shippingName,
            ShippingPhone = shippingPhone,
            ShippingAddress = shippingAddress,
            DeliveryZone = request.DeliveryZone,
            DeliveryFee = deliveryFee,
            SubTotal = subTotal,
            GrandTotal = grandTotal,
            PaymentMethod = "CashOnDelivery"
        };

        foreach (var item in cart.Items)
        {
            var product = products[item.ProductId];
            order.OrderItems.Add(new OrderItem
            {
                ProductId = product.Id,
                ProductName = product.Name,
                UnitPrice = product.Price,
                Quantity = item.Quantity
            });
            product.StockQuantity -= item.Quantity;
        }

        _db.Orders.Add(order);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();

            var currentProducts = await _db.Products
                .AsNoTracking()
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in cart.Items)
            {
                if (!currentProducts.TryGetValue(item.ProductId, out var current) || !current.IsActive)
                {
                    return new PlaceOrderResult(
                        false,
                        ErrorMessage: $"\"{item.ProductName}\" is no longer available.");
                }

                if (item.Quantity > current.StockQuantity)
                {
                    return new PlaceOrderResult(
                        false,
                        ErrorMessage: $"Insufficient stock for \"{current.Name}\" (only {current.StockQuantity} available). Please review your cart.");
                }
            }

            return new PlaceOrderResult(
                false,
                ErrorMessage: "Stock changed while placing your order. Please review your cart and try again.");
        }

        await tx.CommitAsync();
        _cartService.Clear();

        return new PlaceOrderResult(true, OrderId: order.Id);
    }

    public async Task<List<Order>> GetUserOrdersAsync(string userId)
    {
        return await _db.Orders
            .AsNoTracking()
            .Where(o => o.UserId == userId)
            .Include(o => o.OrderItems)
            .OrderByDescending(o => o.OrderDate)
            .ToListAsync();
    }

    public async Task<Order?> GetOrderForUserAsync(int orderId, string userId, bool isAdmin = false)
    {
        var order = await _db.Orders
            .AsNoTracking()
            .Include(o => o.OrderItems)
            .Include(o => o.User)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null || (!isAdmin && order.UserId != userId))
        {
            return null;
        }

        return order;
    }

    public async Task<PagedResult<Order>> GetOrdersAsync(OrderStatus? status, string? orderIdQuery, int page = 1)
    {
        int pageSize = _config.GetValue("AdminPageSize", 15);
        page = Math.Max(1, page);

        IQueryable<Order> q = _db.Orders
            .AsNoTracking()
            .Include(o => o.User);

        if (status.HasValue)
        {
            q = q.Where(o => o.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(orderIdQuery))
        {
            string trimmed = orderIdQuery.Trim();
            if (trimmed.StartsWith("MH-", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed[3..];
            }

            if (int.TryParse(trimmed, out int id) && id > 0)
            {
                q = q.Where(o => o.Id == id);
            }
            else
            {
                return new PagedResult<Order>([], 0, page, pageSize);
            }
        }

        q = q.OrderByDescending(o => o.OrderDate);

        int totalCount = await q.CountAsync();
        List<Order> items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Order>(items, totalCount, page, pageSize);
    }

    public async Task<Order?> GetOrderDetailsAsync(int orderId)
    {
        return await _db.Orders
            .AsNoTracking()
            .Include(o => o.User)
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);
    }

    public async Task<ServiceResult> UpdateStatusAsync(int orderId, OrderStatus newStatus)
    {
        var order = await _db.Orders
            .Include(o => o.OrderItems)
            .FirstOrDefaultAsync(o => o.Id == orderId);

        if (order is null)
        {
            return new ServiceResult(false, "Order not found.");
        }

        if (order.Status == newStatus)
        {
            return new ServiceResult(true);
        }

        if (!OrderStatusRules.CanTransition(order.Status, newStatus))
        {
            return new ServiceResult(false, $"Invalid status transition from {order.Status} to {newStatus}.");
        }

        await using var tx = await _db.Database.BeginTransactionAsync();

        if (newStatus == OrderStatus.Cancelled)
        {
            var productIds = order.OrderItems.Select(i => i.ProductId).Distinct().ToList();
            var products = await _db.Products
                .Where(p => productIds.Contains(p.Id))
                .ToDictionaryAsync(p => p.Id);

            foreach (var item in order.OrderItems)
            {
                if (products.TryGetValue(item.ProductId, out var product))
                {
                    product.StockQuantity += item.Quantity;
                }
            }
        }

        order.Status = newStatus;
        order.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            await tx.RollbackAsync();
            return new ServiceResult(false, "Order was updated by another user. Reload and try again.");
        }

        await tx.CommitAsync();
        return new ServiceResult(true);
    }
}
