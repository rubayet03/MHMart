using MHMart.Models;
using MHMart.Models.Enums;
using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

[Authorize]
public class CheckoutController : Controller
{
    private const string PlaceholderImageUrl = "/images/products/placeholder.jpg";
    private static readonly TimeSpan BdtOffset = TimeSpan.FromHours(6);

    private readonly ICartService _cartService;
    private readonly IOrderService _orderService;
    private readonly IPaymentGatewayService _paymentGatewayService;
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(
        ICartService cartService,
        IOrderService orderService,
        IPaymentGatewayService paymentGatewayService,
        UserManager<ApplicationUser> userManager)
    {
        _cartService = cartService;
        _orderService = orderService;
        _paymentGatewayService = paymentGatewayService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartAsync();
        if (TryGetCartRedirect(cart) is { } redirect)
        {
            return redirect;
        }

        var user = await _userManager.GetUserAsync(User);
        if (user is null)
        {
            return Challenge();
        }

        var vm = new CheckoutViewModel
        {
            ShippingName = user.FullName ?? string.Empty,
            ShippingPhone = user.PhoneNumber ?? string.Empty,
            ShippingAddress = user.DefaultShippingAddress ?? string.Empty,
            DeliveryZone = DeliveryZone.InsideDhaka,
            PaymentMethod = "CashOnDelivery"
        };

        PopulateOrderSummary(vm, cart);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(CheckoutViewModel model)
    {
        var cart = await _cartService.GetCartAsync();
        if (TryGetCartRedirect(cart) is { } redirect)
        {
            return redirect;
        }

        string normalizedPaymentMethod = model.PaymentMethod?.Trim() ?? string.Empty;
        string paymentMethod;
        if (normalizedPaymentMethod.Equals("CashOnDelivery", StringComparison.OrdinalIgnoreCase))
        {
            paymentMethod = "CashOnDelivery";
        }
        else if (normalizedPaymentMethod.Equals("OnlinePayment", StringComparison.OrdinalIgnoreCase))
        {
            paymentMethod = "OnlinePayment";
        }
        else
        {
            paymentMethod = "CashOnDelivery";
            ModelState.AddModelError(nameof(model.PaymentMethod), "Please select a valid payment method.");
        }

        if (!ModelState.IsValid)
        {
            PopulateOrderSummary(model, cart);
            return View(model);
        }

        model.PaymentMethod = paymentMethod;

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var request = new PlaceOrderRequest(
            model.ShippingName,
            model.ShippingPhone,
            model.ShippingAddress,
            model.DeliveryZone,
            paymentMethod);

        var result = await _orderService.PlaceOrderAsync(userId, request);
        if (!result.Success || result.OrderId is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Unable to place your order. Please review your cart and try again.";
            return RedirectToAction("Index", "Cart");
        }

        int orderId = result.OrderId.Value;

        if (model.PaymentMethod == "CashOnDelivery")
        {
            // OrderService.PlaceOrderAsync already clears the session cart for COD on commit.
            TempData["Success"] = $"Order MH-{orderId:D6} placed successfully!";
            return RedirectToAction(nameof(OrderConfirmation), new { id = orderId });
        }

        if (string.IsNullOrWhiteSpace(result.TransactionId))
        {
            TempData["Error"] = "Unable to initialize payment transaction. Please try again.";
            return RedirectToAction("Index", "Cart");
        }

        var order = await _orderService.GetOrderByTransactionIdAsync(result.TransactionId);
        if (order is null)
        {
            TempData["Error"] = "Unable to load order details for payment. Please try again.";
            return RedirectToAction("Index", "Cart");
        }

        var user = await _userManager.GetUserAsync(User);
        var successUrl = Url.Action("Success", "Payment", null, Request.Scheme) ?? "/Payment/Success";
        var failUrl = Url.Action("Fail", "Payment", null, Request.Scheme) ?? "/Payment/Fail";
        var cancelUrl = Url.Action("Cancel", "Payment", null, Request.Scheme) ?? "/Payment/Cancel";

        var gatewayRequest = new PaymentInitiationRequest
        {
            OrderId = order.Id,
            FormattedOrderId = $"MH-{order.Id:D6}",
            TransactionId = result.TransactionId,
            Amount = order.GrandTotal,
            Currency = "BDT",
            CustomerName = order.ShippingName,
            CustomerEmail = user?.Email ?? string.Empty,
            CustomerPhone = order.ShippingPhone,
            ShippingAddress = order.ShippingAddress,
            SuccessUrl = successUrl,
            FailUrl = failUrl,
            CancelUrl = cancelUrl
        };

        var initResult = await _paymentGatewayService.InitiatePaymentAsync(gatewayRequest);
        if (!initResult.Succeeded || string.IsNullOrWhiteSpace(initResult.RedirectUrl))
        {
            await _orderService.FinalizeOnlinePaymentAsync(new PaymentVerificationResult
            {
                IsValid = false,
                Outcome = PaymentStatus.Failed,
                TransactionId = result.TransactionId,
                FailureReason = initResult.ErrorMessage ?? "Could not initialize payment gateway."
            });

            TempData["Error"] = initResult.ErrorMessage ?? "Could not connect to the payment gateway. Please try again.";
            return RedirectToAction("Index", "Cart");
        }

        return Redirect(initResult.RedirectUrl);
    }

    [HttpGet("/Checkout/OrderConfirmation/{id:int}")]
    public async Task<IActionResult> OrderConfirmation(int id)
    {
        if (id <= 0)
        {
            return NotFound();
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        bool isAdmin = User.IsInRole("Admin");
        var order = await _orderService.GetOrderForUserAsync(id, userId, isAdmin);
        if (order is null)
        {
            return NotFound();
        }

        var vm = new OrderConfirmationViewModel
        {
            OrderId = order.Id,
            OrderDateBdt = order.OrderDate.ToOffset(BdtOffset),
            Status = order.Status,
            ShippingName = order.ShippingName,
            ShippingPhone = order.ShippingPhone,
            ShippingAddress = order.ShippingAddress,
            DeliveryZone = order.DeliveryZone,
            PaymentMethod = order.PaymentMethod,
            SubTotal = order.SubTotal,
            DeliveryFee = order.DeliveryFee,
            GrandTotal = order.GrandTotal,
            Items = order.OrderItems
                .Select(i => new OrderConfirmationItemViewModel
                {
                    ProductName = i.ProductName,
                    UnitPrice = i.UnitPrice,
                    Quantity = i.Quantity
                })
                .ToList()
        };

        return View(vm);
    }

    private IActionResult? TryGetCartRedirect(CartSummaryViewModel cart)
    {
        if (cart.IsEmpty)
        {
            if (cart.Warnings.Count > 0)
            {
                TempData["Warning"] = string.Join(" ", cart.Warnings);
            }

            TempData["Error"] = "Your cart is empty. Add items before checking out.";
            return RedirectToAction("Index", "Cart");
        }

        if (cart.Warnings.Count > 0)
        {
            TempData["Warning"] = string.Join(" ", cart.Warnings);
            return RedirectToAction("Index", "Cart");
        }

        return null;
    }

    private void PopulateOrderSummary(CheckoutViewModel model, CartSummaryViewModel cart)
    {
        model.Items = cart.Items
            .Select(item => new CartItemViewModel
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                ImageUrl = string.IsNullOrWhiteSpace(item.ImageUrl) ? PlaceholderImageUrl : item.ImageUrl,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                StockQuantity = item.StockQuantity
            })
            .ToList();

        model.SubTotal = cart.SubTotal;
        model.InsideDhakaFee = _orderService.CalculateDeliveryFee(DeliveryZone.InsideDhaka);
        model.OutsideDhakaFee = _orderService.CalculateDeliveryFee(DeliveryZone.OutsideDhaka);
    }
}
