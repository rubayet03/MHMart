using System.Text.Json;
using MHMart.Data;
using Microsoft.EntityFrameworkCore;

namespace MHMart.Services;

public class CartService : ICartService
{
    private const string SessionCartKey = "MHMart.Cart";

    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly ApplicationDbContext _db;

    public CartService(IHttpContextAccessor httpContextAccessor, ApplicationDbContext db)
    {
        _httpContextAccessor = httpContextAccessor;
        _db = db;
    }

    private ISession Session =>
        _httpContextAccessor.HttpContext?.Session
        ?? throw new InvalidOperationException("Session is not available on the current HttpContext.");

    public async Task<CartSummaryViewModel> GetCartAsync()
    {
        var sessionItems = ReadSessionItems();
        var result = new CartSummaryViewModel();

        if (sessionItems.Count == 0)
            return result;

        var productIds = sessionItems.Select(i => i.ProductId).Distinct().ToList();

        var productsById = await _db.Products
            .AsNoTracking()
            .Where(p => productIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id);

        var reconciledSession = new List<CartSessionItem>();
        bool sessionChanged = false;

        foreach (var item in sessionItems)
        {
            if (!productsById.TryGetValue(item.ProductId, out var product))
            {
                result.Warnings.Add("An unavailable product was removed from your cart.");
                sessionChanged = true;
                continue;
            }

            if (!product.IsActive)
            {
                result.Warnings.Add($"\"{product.Name}\" is no longer available and was removed from your cart.");
                sessionChanged = true;
                continue;
            }

            if (product.StockQuantity <= 0)
            {
                result.Warnings.Add($"\"{product.Name}\" is now out of stock and was removed from your cart.");
                sessionChanged = true;
                continue;
            }

            int validQty = item.Quantity;
            if (validQty > product.StockQuantity)
            {
                validQty = product.StockQuantity;
                result.Warnings.Add($"Quantity for \"{product.Name}\" was adjusted to {validQty} (maximum available stock).");
                sessionChanged = true;
            }

            if (validQty <= 0)
            {
                sessionChanged = true;
                continue;
            }

            reconciledSession.Add(new CartSessionItem
            {
                ProductId = product.Id,
                Quantity = validQty
            });

            result.Items.Add(new CartLineViewModel
            {
                ProductId = product.Id,
                ProductName = product.Name,
                ImageUrl = product.ImageUrl,
                UnitPrice = product.Price,
                Quantity = validQty,
                StockQuantity = product.StockQuantity
            });
        }

        if (sessionChanged)
        {
            WriteSessionItems(reconciledSession);
        }

        return result;
    }

    public async Task<CartActionResult> AddAsync(int productId, int quantity = 1)
    {
        if (quantity < 1)
            return new CartActionResult(false, "Quantity must be at least 1.");

        var product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null || !product.IsActive)
            return new CartActionResult(false, "This product is not available.");

        if (product.StockQuantity <= 0)
            return new CartActionResult(false, $"\"{product.Name}\" is currently out of stock.");

        var sessionItems = ReadSessionItems();
        var existing = sessionItems.FirstOrDefault(i => i.ProductId == productId);
        int currentQty = existing?.Quantity ?? 0;
        int desiredQty = currentQty + quantity;

        if (desiredQty > product.StockQuantity)
        {
            if (existing is null)
            {
                sessionItems.Add(new CartSessionItem { ProductId = productId, Quantity = product.StockQuantity });
            }
            else
            {
                existing.Quantity = product.StockQuantity;
            }

            WriteSessionItems(sessionItems);
            return new CartActionResult(
                Success: true,
                Message: $"Only {product.StockQuantity} available for \"{product.Name}\". Cart updated to maximum stock.",
                IsWarning: true);
        }

        if (existing is null)
        {
            sessionItems.Add(new CartSessionItem { ProductId = productId, Quantity = desiredQty });
        }
        else
        {
            existing.Quantity = desiredQty;
        }

        WriteSessionItems(sessionItems);
        return new CartActionResult(true, $"Added \"{product.Name}\" to your cart.");
    }

    public async Task<CartActionResult> UpdateQuantityAsync(int productId, int quantity)
    {
        var sessionItems = ReadSessionItems();
        var existing = sessionItems.FirstOrDefault(i => i.ProductId == productId);

        if (existing is null)
            return new CartActionResult(false, "Item not found in cart.");

        if (quantity <= 0)
        {
            sessionItems.Remove(existing);
            WriteSessionItems(sessionItems);
            return new CartActionResult(true, "Item removed from cart.");
        }

        var product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productId);

        if (product is null || !product.IsActive || product.StockQuantity <= 0)
        {
            sessionItems.Remove(existing);
            WriteSessionItems(sessionItems);
            return new CartActionResult(
                Success: false,
                Message: "This product is no longer available and was removed from your cart.",
                IsWarning: true);
        }

        if (quantity > product.StockQuantity)
        {
            existing.Quantity = product.StockQuantity;
            WriteSessionItems(sessionItems);
            return new CartActionResult(
                Success: true,
                Message: $"Only {product.StockQuantity} available for \"{product.Name}\". Quantity clamped to available stock.",
                IsWarning: true);
        }

        existing.Quantity = quantity;
        WriteSessionItems(sessionItems);
        return new CartActionResult(true, "Cart updated.");
    }

    public void Remove(int productId)
    {
        var sessionItems = ReadSessionItems();
        int removed = sessionItems.RemoveAll(i => i.ProductId == productId);
        if (removed > 0)
        {
            WriteSessionItems(sessionItems);
        }
    }

    public void Clear()
    {
        Session.Remove(SessionCartKey);
    }

    public int GetItemCount()
    {
        return ReadSessionItems().Sum(i => i.Quantity);
    }

    public async Task<decimal> GetSubtotalAsync()
    {
        var cart = await GetCartAsync();
        return cart.SubTotal;
    }

    private List<CartSessionItem> ReadSessionItems()
    {
        string? json = Session.GetString(SessionCartKey);
        if (string.IsNullOrWhiteSpace(json))
            return new List<CartSessionItem>();

        try
        {
            return JsonSerializer.Deserialize<List<CartSessionItem>>(json) ?? new List<CartSessionItem>();
        }
        catch (JsonException)
        {
            Session.Remove(SessionCartKey);
            return new List<CartSessionItem>();
        }
    }

    private void WriteSessionItems(List<CartSessionItem> items)
    {
        if (items.Count == 0)
        {
            Session.Remove(SessionCartKey);
            return;
        }

        string json = JsonSerializer.Serialize(items);
        Session.SetString(SessionCartKey, json);
    }
}