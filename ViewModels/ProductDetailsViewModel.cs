namespace MHMart.ViewModels;

public class ProductDetailsViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ImageUrl { get; set; } = "/images/products/placeholder.jpg";
    public bool IsFeatured { get; set; }
    public int LowStockThreshold { get; set; } = 5;
    public decimal InsideDhakaFee { get; set; } = 60m;
    public decimal OutsideDhakaFee { get; set; } = 120m;
    public IReadOnlyList<ProductCardViewModel> RelatedProducts { get; set; } = Array.Empty<ProductCardViewModel>();

    public bool IsOutOfStock => StockQuantity <= 0;
    public bool IsLowStock => StockQuantity > 0 && StockQuantity <= LowStockThreshold;
}
