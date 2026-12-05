using MHMart.Models;
using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

public class ProductsController : Controller
{
    private const string PlaceholderImageUrl = "/images/products/placeholder.jpg";

    private static readonly HashSet<string> AllowedSorts = new(StringComparer.OrdinalIgnoreCase)
    {
        "newest",
        "price_asc",
        "price_desc",
        "name_asc"
    };

    private readonly IProductService _productService;
    private readonly ICategoryService _categoryService;
    private readonly IConfiguration _configuration;

    public ProductsController(
        IProductService productService,
        ICategoryService categoryService,
        IConfiguration configuration)
    {
        _productService = productService;
        _categoryService = categoryService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        string? searchQuery,
        int? categoryId,
        string sort = "newest",
        int page = 1)
    {
        string? normalizedQuery = NormalizeSearchQuery(searchQuery);
        string normalizedSort = NormalizeSort(sort);
        int? normalizedCategoryId = categoryId is > 0 ? categoryId : null;
        page = Math.Max(1, page);

        int pageSize = _configuration.GetValue("StorefrontPageSize", 12);
        int lowStockThreshold = _configuration.GetValue("LowStockThreshold", 5);

        var categories = await _categoryService.GetAllAsync();
        var pagedProducts = await _productService.SearchAsync(
            normalizedQuery,
            normalizedCategoryId,
            normalizedSort,
            page);

        if (pagedProducts.TotalPages > 0 && page > pagedProducts.TotalPages)
        {
            page = pagedProducts.TotalPages;
            pagedProducts = await _productService.SearchAsync(
                normalizedQuery,
                normalizedCategoryId,
                normalizedSort,
                page);
        }

        string? selectedCategoryName = normalizedCategoryId.HasValue
            ? categories.FirstOrDefault(c => c.Id == normalizedCategoryId.Value)?.Name
            : null;

        var routeValues = new Dictionary<string, string?>();
        if (!string.IsNullOrEmpty(normalizedQuery))
        {
            routeValues["searchQuery"] = normalizedQuery;
        }
        if (normalizedCategoryId.HasValue)
        {
            routeValues["categoryId"] = normalizedCategoryId.Value.ToString();
        }
        if (!string.Equals(normalizedSort, "newest", StringComparison.Ordinal))
        {
            routeValues["sort"] = normalizedSort;
        }

        var viewModel = new ProductCatalogViewModel
        {
            Products = pagedProducts.Items
                .Select(p => MapToCardViewModel(p, lowStockThreshold))
                .ToList(),
            Categories = categories,
            SearchQuery = normalizedQuery,
            CategoryId = normalizedCategoryId,
            SelectedCategoryName = selectedCategoryName,
            Sort = normalizedSort,
            Pagination = new PaginationViewModel
            {
                CurrentPage = pagedProducts.TotalPages == 0 ? 1 : page,
                TotalPages = pagedProducts.TotalPages,
                TotalItems = pagedProducts.TotalCount,
                PageSize = pagedProducts.PageSize > 0 ? pagedProducts.PageSize : pageSize,
                Action = "Index",
                Controller = "Products",
                RouteValues = routeValues
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var product = await _productService.GetByIdAsync(id);
        if (product is null || !product.IsActive)
        {
            return NotFound();
        }

        int lowStockThreshold = _configuration.GetValue("LowStockThreshold", 5);
        decimal insideDhakaFee = _configuration.GetValue("DeliveryFees:InsideDhaka", 60m);
        decimal outsideDhakaFee = _configuration.GetValue("DeliveryFees:OutsideDhaka", 120m);

        var relatedResult = await _productService.SearchAsync(
            query: null,
            categoryId: product.CategoryId,
            sort: "newest",
            page: 1);

        var relatedProducts = relatedResult.Items
            .Where(p => p.Id != product.Id)
            .Take(4)
            .Select(p => MapToCardViewModel(p, lowStockThreshold))
            .ToList();

        var viewModel = new ProductDetailsViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            CategoryName = product.Category?.Name ?? string.Empty,
            ImageUrl = ResolveImageUrl(product.ImageUrl),
            IsFeatured = product.IsFeatured,
            LowStockThreshold = lowStockThreshold,
            InsideDhakaFee = insideDhakaFee,
            OutsideDhakaFee = outsideDhakaFee,
            RelatedProducts = relatedProducts
        };

        return View(viewModel);
    }

    private static string? NormalizeSearchQuery(string? searchQuery)
    {
        if (string.IsNullOrWhiteSpace(searchQuery))
        {
            return null;
        }

        string trimmed = searchQuery.Trim();
        return trimmed.Length > 100 ? trimmed[..100] : trimmed;
    }

    private static string NormalizeSort(string? sort)
    {
        if (string.IsNullOrWhiteSpace(sort))
        {
            return "newest";
        }

        string trimmed = sort.Trim();
        return AllowedSorts.Contains(trimmed)
            ? trimmed.ToLowerInvariant()
            : "newest";
    }

    private static string ResolveImageUrl(string? imageUrl) =>
        string.IsNullOrWhiteSpace(imageUrl) ? PlaceholderImageUrl : imageUrl;

    private static ProductCardViewModel MapToCardViewModel(Product product, int lowStockThreshold)
    {
        product.ImageUrl = ResolveImageUrl(product.ImageUrl);
        return new ProductCardViewModel
        {
            Product = product,
            LowStockThreshold = lowStockThreshold
        };
    }
}
