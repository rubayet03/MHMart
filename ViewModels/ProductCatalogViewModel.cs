using MHMart.Models;

namespace MHMart.ViewModels;

public class ProductCatalogViewModel
{
    public IReadOnlyList<ProductCardViewModel> Products { get; set; } = Array.Empty<ProductCardViewModel>();
    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();
    public string? SearchQuery { get; set; }
    public int? CategoryId { get; set; }
    public string? SelectedCategoryName { get; set; }
    public string Sort { get; set; } = "newest";
    public PaginationViewModel Pagination { get; set; } = new();

    public bool HasActiveFilters => !string.IsNullOrWhiteSpace(SearchQuery) || CategoryId.HasValue;
}
