using MHMart.Models;
using MHMart.Models.Enums;
using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

[Authorize]
public class MockGatewayController : Controller
{
    private readonly IOrderService _orderService;
    private readonly UserManager<ApplicationUser> _userManager;

    public MockGatewayController(
        IOrderService orderService,
        UserManager<ApplicationUser> userManager)
    {
        _orderService = orderService;
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Pay(string? tranId)
    {
        if (string.IsNullOrWhiteSpace(tranId))
        {
            return NotFound();
        }

        var order = await _orderService.GetOrderByTransactionIdAsync(tranId);
        if (order is null)
        {
            return NotFound();
        }

        var currentUserId = _userManager.GetUserId(User);
        var isAdmin = User.IsInRole("Admin");
        if (order.UserId != currentUserId && !isAdmin)
        {
            return NotFound();
        }

        if (order.PaymentStatus == PaymentStatus.Paid)
        {
            TempData["Success"] = $"Order MH-{order.Id:D6} is already paid.";
            return RedirectToAction(nameof(CheckoutController.OrderConfirmation), "Checkout", new { id = order.Id });
        }

        if (order.PaymentStatus != PaymentStatus.Pending)
        {
            TempData["Warning"] = "This payment session is no longer active.";
            return RedirectToAction("Index", "Cart");
        }

        var vm = new MockGatewayViewModel
        {
            OrderId = order.Id,
            FormattedOrderId = $"MH-{order.Id:D6}",
            TransactionId = order.TransactionId ?? tranId.Trim(),
            Amount = order.GrandTotal,
            CustomerName = order.ShippingName,
            CustomerPhone = order.ShippingPhone,
            ItemCount = order.OrderItems.Sum(i => i.Quantity),
            DefaultChannel = "bKash"
        };

        return View(vm);
    }
}
