namespace MHMart.ViewModels;

public class AdminProductListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; }
}

public class AdminProductListViewModel
{
    public IReadOnlyList<AdminProductListItemViewModel> Products { get; set; } = [];
    public string? SearchQuery { get; set; }
    public int LowStockThreshold { get; set; }
    public int TotalCount { get; set; }
    public PaginationViewModel Pagination { get; set; } = new();
}
