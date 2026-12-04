namespace MHMart.Services;

public class CartSessionItem
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
}

public class CartLineViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public decimal LineTotal => UnitPrice * Quantity;
}

public class CartSummaryViewModel
{
    public List<CartLineViewModel> Items { get; set; } = new();
    public List<string> Warnings { get; set; } = new();
    public int TotalQuantity => Items.Sum(i => i.Quantity);
    public decimal SubTotal => Items.Sum(i => i.LineTotal);
    public bool IsEmpty => Items.Count == 0;
}

public record CartActionResult(
    bool Success,
    string? Message = null,
    bool IsWarning = false);

public interface ICartService
{
    Task<CartSummaryViewModel> GetCartAsync();
    Task<CartActionResult> AddAsync(int productId, int quantity = 1);
    Task<CartActionResult> UpdateQuantityAsync(int productId, int quantity);
    void Remove(int productId);
    void Clear();
    int GetItemCount();
    Task<decimal> GetSubtotalAsync();
}