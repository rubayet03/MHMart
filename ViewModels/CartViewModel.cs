namespace MHMart.ViewModels;

public class CartItemViewModel
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = "/images/products/placeholder.jpg";
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public int StockQuantity { get; set; }
    public int LowStockThreshold { get; set; } = 5;

    public decimal LineTotal => UnitPrice * Quantity;
    public bool IsLowStock => StockQuantity > 0 && StockQuantity <= LowStockThreshold;
}

public class CartViewModel
{
    public IReadOnlyList<CartItemViewModel> Items { get; set; } = Array.Empty<CartItemViewModel>();
    public decimal SubTotal { get; set; }
    public int TotalItems { get; set; }
    public bool IsEmpty => Items.Count == 0;
    public int LowStockThreshold { get; set; } = 5;
    public decimal InsideDhakaFee { get; set; } = 60m;
    public decimal OutsideDhakaFee { get; set; } = 120m;
}
