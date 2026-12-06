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
    private readonly UserManager<ApplicationUser> _userManager;

    public CheckoutController(
        ICartService cartService,
        IOrderService orderService,
        UserManager<ApplicationUser> userManager)
    {
        _cartService = cartService;
        _orderService = orderService;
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
            DeliveryZone = DeliveryZone.InsideDhaka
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

        if (!ModelState.IsValid)
        {
            PopulateOrderSummary(model, cart);
            return View(model);
        }

        var userId = _userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
        {
            return Challenge();
        }

        var request = new PlaceOrderRequest(
            model.ShippingName,
            model.ShippingPhone,
            model.ShippingAddress,
            model.DeliveryZone);

        var result = await _orderService.PlaceOrderAsync(userId, request);
        if (!result.Success || result.OrderId is null)
        {
            TempData["Error"] = result.ErrorMessage ?? "Unable to place your order. Please review your cart and try again.";
            return RedirectToAction("Index", "Cart");
        }

        // OrderService.PlaceOrderAsync already clears the session cart on commit.
        int orderId = result.OrderId.Value;
        TempData["Success"] = $"Order MH-{orderId:D6} placed successfully!";
        return RedirectToAction(nameof(OrderConfirmation), new { id = orderId });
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
