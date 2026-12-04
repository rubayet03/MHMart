namespace MHMart.Models.Enums;

public static class OrderStatusRules
{
    private static readonly IReadOnlyDictionary<OrderStatus, OrderStatus[]> Next =
        new Dictionary<OrderStatus, OrderStatus[]>
        {
            [OrderStatus.Pending]    = [OrderStatus.Processing, OrderStatus.Cancelled],
            [OrderStatus.Processing] = [OrderStatus.Shipped, OrderStatus.Cancelled],
            [OrderStatus.Shipped]    = [OrderStatus.Delivered, OrderStatus.Cancelled],
            [OrderStatus.Delivered]  = [],
            [OrderStatus.Cancelled]  = [],
        };

    public static IReadOnlyList<OrderStatus> AllowedNext(OrderStatus from) => Next[from];
    public static bool CanTransition(OrderStatus from, OrderStatus to) => Next[from].Contains(to);
}
