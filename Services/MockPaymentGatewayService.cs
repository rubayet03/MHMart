using MHMart.Models.Enums;

namespace MHMart.Services;

public class MockPaymentGatewayService : IPaymentGatewayService
{
    public string ProviderName => "Mock";

    public Task<PaymentInitiationResult> InitiatePaymentAsync(
        PaymentInitiationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (string.IsNullOrWhiteSpace(request.TransactionId))
        {
            return Task.FromResult(PaymentInitiationResult.Failure("Transaction ID is required."));
        }

        if (request.Amount <= 0)
        {
            return Task.FromResult(PaymentInitiationResult.Failure("Payment amount must be greater than zero."));
        }

        if (string.IsNullOrWhiteSpace(request.SuccessUrl) ||
            string.IsNullOrWhiteSpace(request.FailUrl) ||
            string.IsNullOrWhiteSpace(request.CancelUrl))
        {
            return Task.FromResult(PaymentInitiationResult.Failure("Gateway callback URLs are required."));
        }

        var redirectUrl = $"/MockGateway/Pay?tranId={Uri.EscapeDataString(request.TransactionId.Trim())}";
        return Task.FromResult(PaymentInitiationResult.Success(redirectUrl));
    }

    public Task<PaymentVerificationResult> VerifyPaymentAsync(
        PaymentCallbackPayload payload,
        decimal expectedAmount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(payload);

        var tranId = payload.TransactionId?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(tranId))
        {
            return Task.FromResult(new PaymentVerificationResult
            {
                IsValid = false,
                Outcome = PaymentStatus.Failed,
                FailureReason = "Missing transaction ID."
            });
        }

        var status = payload.Status?.Trim().ToUpperInvariant() ?? string.Empty;
        var channel = string.IsNullOrWhiteSpace(payload.SelectedChannel)
            ? null
            : payload.SelectedChannel.Trim();

        if (status is "VALID" or "SUCCESS")
        {
            if (payload.Amount.HasValue && Math.Abs(payload.Amount.Value - expectedAmount) > 0.01m)
            {
                return Task.FromResult(new PaymentVerificationResult
                {
                    IsValid = false,
                    Outcome = PaymentStatus.Failed,
                    TransactionId = tranId,
                    Channel = channel,
                    FailureReason = "Paid amount does not match the order total."
                });
            }

            var gatewayRef = string.IsNullOrWhiteSpace(payload.GatewayReference)
                ? $"MOCK-REF-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}"
                : payload.GatewayReference.Trim();

            return Task.FromResult(new PaymentVerificationResult
            {
                IsValid = true,
                Outcome = PaymentStatus.Paid,
                TransactionId = tranId,
                GatewayReference = gatewayRef,
                Channel = channel
            });
        }

        if (status == "CANCELLED")
        {
            return Task.FromResult(new PaymentVerificationResult
            {
                IsValid = true,
                Outcome = PaymentStatus.Cancelled,
                TransactionId = tranId,
                GatewayReference = payload.GatewayReference?.Trim(),
                Channel = channel,
                FailureReason = "Payment was cancelled by the customer."
            });
        }

        if (status == "FAILED")
        {
            return Task.FromResult(new PaymentVerificationResult
            {
                IsValid = true,
                Outcome = PaymentStatus.Failed,
                TransactionId = tranId,
                GatewayReference = payload.GatewayReference?.Trim(),
                Channel = channel,
                FailureReason = "Payment was declined by the payment gateway."
            });
        }

        return Task.FromResult(new PaymentVerificationResult
        {
            IsValid = false,
            Outcome = PaymentStatus.Failed,
            TransactionId = tranId,
            FailureReason = $"Unrecognized payment status '{payload.Status}'."
        });
    }
}
