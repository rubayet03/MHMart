using MHMart.Models.Enums;

namespace MHMart.Services;

public sealed class PaymentInitiationRequest
{
    public int OrderId { get; init; }
    public string FormattedOrderId { get; init; } = string.Empty;
    public string TransactionId { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string Currency { get; init; } = "BDT";
    public string CustomerName { get; init; } = string.Empty;
    public string CustomerEmail { get; init; } = string.Empty;
    public string CustomerPhone { get; init; } = string.Empty;
    public string ShippingAddress { get; init; } = string.Empty;
    public string SuccessUrl { get; init; } = string.Empty;
    public string FailUrl { get; init; } = string.Empty;
    public string CancelUrl { get; init; } = string.Empty;
}

public sealed class PaymentInitiationResult
{
    public bool Succeeded { get; init; }
    public string? RedirectUrl { get; init; }
    public string? ErrorMessage { get; init; }

    public static PaymentInitiationResult Success(string redirectUrl) =>
        new() { Succeeded = true, RedirectUrl = redirectUrl };

    public static PaymentInitiationResult Failure(string errorMessage) =>
        new() { Succeeded = false, ErrorMessage = errorMessage };
}

public sealed class PaymentCallbackPayload
{
    public string TransactionId { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string? GatewayReference { get; init; }
    public string? SelectedChannel { get; init; }
    public decimal? Amount { get; init; }
}

public sealed class PaymentVerificationResult
{
    public bool IsValid { get; init; }
    public PaymentStatus Outcome { get; init; }
    public string TransactionId { get; init; } = string.Empty;
    public string? GatewayReference { get; init; }
    public string? Channel { get; init; }
    public string? FailureReason { get; init; }
}
