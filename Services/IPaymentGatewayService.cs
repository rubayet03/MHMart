namespace MHMart.Services;

public interface IPaymentGatewayService
{
    string ProviderName { get; }

    Task<PaymentInitiationResult> InitiatePaymentAsync(
        PaymentInitiationRequest request,
        CancellationToken cancellationToken = default);

    Task<PaymentVerificationResult> VerifyPaymentAsync(
        PaymentCallbackPayload payload,
        decimal expectedAmount,
        CancellationToken cancellationToken = default);
}
