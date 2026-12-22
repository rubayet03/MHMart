using MHMart.Models.Enums;
using MHMart.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

public class PaymentController : Controller
{
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly IOrderService _orderService;
    private readonly ICartService _cartService;

    public PaymentController(
        IPaymentGatewayService paymentGatewayService,
        IOrderService orderService,
        ICartService cartService)
    {
        _paymentGatewayService = paymentGatewayService;
        _orderService = orderService;
        _cartService = cartService;
    }

    [HttpPost]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public Task<IActionResult> Success(
        [FromForm] string? tran_id,
        [FromForm] string? status,
        [FromForm] string? val_id,
        [FromForm] string? channel,
        [FromForm] decimal? amount) =>
        HandleCallbackAsync(tran_id, "VALID", status, val_id, channel, amount);

    [HttpPost]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public Task<IActionResult> Fail(
        [FromForm] string? tran_id,
        [FromForm] string? status,
        [FromForm] string? val_id,
        [FromForm] string? channel,
        [FromForm] decimal? amount) =>
        HandleCallbackAsync(tran_id, "FAILED", status, val_id, channel, amount);

    [HttpPost]
    [AllowAnonymous]
    [IgnoreAntiforgeryToken]
    public Task<IActionResult> Cancel(
        [FromForm] string? tran_id,
        [FromForm] string? status,
        [FromForm] string? val_id,
        [FromForm] string? channel,
        [FromForm] decimal? amount) =>
        HandleCallbackAsync(tran_id, "CANCELLED", status, val_id, channel, amount);

    private async Task<IActionResult> HandleCallbackAsync(
        string? tranId,
        string fallbackStatus,
        string? status,
        string? gatewayRef,
        string? channel,
        decimal? amount)
    {
        if (string.IsNullOrWhiteSpace(tranId))
        {
            TempData["Error"] = "Invalid payment callback: missing transaction ID.";
            return RedirectToAction("Index", "Cart");
        }

        var order = await _orderService.GetOrderByTransactionIdAsync(tranId);
        if (order is null)
        {
            TempData["Error"] = "Order not found for this payment transaction.";
            return RedirectToAction("Index", "Cart");
        }

        var payload = new PaymentCallbackPayload
        {
            TransactionId = tranId.Trim(),
            Status = string.IsNullOrWhiteSpace(status) ? fallbackStatus : status.Trim(),
            GatewayReference = gatewayRef,
            SelectedChannel = channel,
            Amount = amount
        };

        var verification = await _paymentGatewayService.VerifyPaymentAsync(payload, order.GrandTotal);
        var finalization = await _orderService.FinalizeOnlinePaymentAsync(verification);

        if (!finalization.Succeeded)
        {
            TempData["Error"] = finalization.ErrorMessage ?? "Could not process payment result.";
            return RedirectToAction("Index", "Cart");
        }

        if (finalization.FinalPaymentStatus == PaymentStatus.Paid)
        {
            _cartService.Clear();
            TempData["Success"] = $"Payment successful! Order MH-{order.Id:D6} is confirmed.";
            return RedirectToAction(nameof(CheckoutController.OrderConfirmation), "Checkout", new { id = order.Id });
        }

        if (finalization.FinalPaymentStatus == PaymentStatus.Cancelled)
        {
            TempData["Warning"] = $"Payment for order MH-{order.Id:D6} was cancelled. Your cart items are still available.";
            return RedirectToAction("Index", "Cart");
        }

        TempData["Error"] = finalization.ErrorMessage ?? $"Payment for order MH-{order.Id:D6} failed. Please try again.";
        return RedirectToAction("Index", "Cart");
    }
}
