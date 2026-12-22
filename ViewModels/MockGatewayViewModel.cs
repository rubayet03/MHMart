namespace MHMart.ViewModels;

public class MockGatewayViewModel
{
    public int OrderId { get; init; }
    public string FormattedOrderId { get; init; } = string.Empty;
    public string TransactionId { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public int ItemCount { get; init; }
    public string DefaultChannel { get; init; } = "bKash";
}
