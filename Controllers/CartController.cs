using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

public class CartController : Controller
{
    private const string PlaceholderImageUrl = "/images/products/placeholder.jpg";

    private readonly ICartService _cartService;
    private readonly IConfiguration _configuration;

    public CartController(ICartService cartService, IConfiguration configuration)
    {
        _cartService = cartService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var cart = await _cartService.GetCartAsync();
        AppendReconciliationWarnings(cart.Warnings);

        int lowStockThreshold = _configuration.GetValue("LowStockThreshold", 5);
        decimal insideDhakaFee = _configuration.GetValue("DeliveryFees:InsideDhaka", 60m);
        decimal outsideDhakaFee = _configuration.GetValue("DeliveryFees:OutsideDhaka", 120m);

        var items = cart.Items
            .Select(item => new CartItemViewModel
            {
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                CategoryName = string.Empty,
                ImageUrl = string.IsNullOrWhiteSpace(item.ImageUrl) ? PlaceholderImageUrl : item.ImageUrl,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                StockQuantity = item.StockQuantity,
                LowStockThreshold = lowStockThreshold
            })
            .ToList();

        var viewModel = new CartViewModel
        {
            Items = items,
            SubTotal = cart.SubTotal,
            TotalItems = cart.TotalQuantity,
            LowStockThreshold = lowStockThreshold,
            InsideDhakaFee = insideDhakaFee,
            OutsideDhakaFee = outsideDhakaFee
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AddToCart(int productId, int quantity = 1, string? returnUrl = null)
    {
        if (quantity < 1)
        {
            quantity = 1;
        }

        var result = await _cartService.AddAsync(productId, quantity);

        bool isAjax = string.Equals(
            Request.Headers["X-Requested-With"],
            "XMLHttpRequest",
            StringComparison.OrdinalIgnoreCase);

        if (isAjax)
        {
            string type = result.IsWarning
                ? "warning"
                : (result.Success ? "success" : "error");

            return Json(new
            {
                success = result.Success,
                type,
                message = result.Message ?? string.Empty,
                cartCount = _cartService.GetItemCount()
            });
        }

        FlashCartResult(result);

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        string referer = Request.Headers.Referer.ToString();
        if (Uri.TryCreate(referer, UriKind.Absolute, out var refererUri) &&
            string.Equals(refererUri.Host, Request.Host.Host, StringComparison.OrdinalIgnoreCase) &&
            refererUri.Port == (Request.Host.Port ?? (refererUri.Scheme == "https" ? 443 : 80)) &&
            Url.IsLocalUrl(refererUri.PathAndQuery))
        {
            return LocalRedirect(refererUri.PathAndQuery);
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity(int productId, int quantity)
    {
        var result = await _cartService.UpdateQuantityAsync(productId, quantity);
        FlashCartResult(result);

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RemoveFromCart(int productId)
    {
        _cartService.Remove(productId);
        TempData["Success"] = "Item removed from your cart.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Clear()
    {
        _cartService.Clear();
        TempData["Success"] = "Your cart has been cleared.";

        return RedirectToAction(nameof(Index));
    }

    private void AppendReconciliationWarnings(IReadOnlyList<string> warnings)
    {
        if (warnings.Count == 0)
        {
            return;
        }

        var messages = new List<string>();
        if (TempData["Warning"] is string existingWarning && !string.IsNullOrWhiteSpace(existingWarning))
        {
            messages.Add(existingWarning);
        }

        foreach (string warning in warnings)
        {
            if (!string.IsNullOrWhiteSpace(warning) && !messages.Contains(warning, StringComparer.Ordinal))
            {
                messages.Add(warning);
            }
        }

        if (messages.Count > 0)
        {
            TempData["Warning"] = string.Join(" ", messages);
        }
    }

    private void FlashCartResult(CartActionResult result)
    {
        if (string.IsNullOrWhiteSpace(result.Message))
        {
            return;
        }

        if (result.IsWarning)
        {
            TempData["Warning"] = result.Message;
        }
        else if (result.Success)
        {
            TempData["Success"] = result.Message;
        }
        else
        {
            TempData["Error"] = result.Message;
        }
    }
}
