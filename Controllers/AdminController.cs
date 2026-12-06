using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string PlaceholderImageUrl = "/images/products/placeholder.jpg";
    private static readonly TimeSpan BdOffset = TimeSpan.FromHours(6);
    private static readonly HashSet<string> AllowedPeriods = new(StringComparer.Ordinal)
    {
        "weekly",
        "monthly",
        "yearly"
    };

    private readonly IAnalyticsService _analyticsService;
    private readonly ICategoryService _categoryService;
    private readonly IProductService _productService;
    private readonly IConfiguration _configuration;

    public AdminController(
        IAnalyticsService analyticsService,
        ICategoryService categoryService,
        IProductService productService,
        IConfiguration configuration)
    {
        _analyticsService = analyticsService;
        _categoryService = categoryService;
        _productService = productService;
        _configuration = configuration;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var summary = await _analyticsService.GetSummaryAsync();
        var recentOrders = await _analyticsService.GetRecentOrdersAsync(5);

        var viewModel = new AdminDashboardViewModel
        {
            TotalProducts = summary.TotalProducts,
            TotalOrders = summary.TotalOrders,
            PendingOrders = summary.PendingOrders,
            TotalRevenue = summary.TotalRevenue,
            RecentOrders = recentOrders
                .Select(order => new AdminRecentOrderItemViewModel
                {
                    OrderId = order.Id,
                    CustomerName = !string.IsNullOrWhiteSpace(order.User?.FullName)
                        ? order.User.FullName
                        : order.ShippingName,
                    OrderDateUtc6 = order.OrderDate.ToOffset(BdOffset),
                    Status = order.Status,
                    GrandTotal = order.GrandTotal
                })
                .ToList()
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> GetSalesData(string? period)
    {
        string normalizedPeriod = string.IsNullOrWhiteSpace(period)
            ? "weekly"
            : period.Trim().ToLowerInvariant();

        if (!AllowedPeriods.Contains(normalizedPeriod))
        {
            return BadRequest(new { error = "Invalid period. Allowed values: weekly, monthly, yearly." });
        }

        var chartData = await _analyticsService.GetSalesChartAsync(normalizedPeriod);
        if (chartData is null)
        {
            return BadRequest(new { error = "Invalid period. Allowed values: weekly, monthly, yearly." });
        }

        return Json(new
        {
            period = chartData.Period,
            labels = chartData.Labels,
            totals = chartData.Totals,
            orderCounts = chartData.OrderCounts
        });
    }

    [HttpGet]
    public async Task<IActionResult> Categories()
    {
        var categories = await _categoryService.GetAllWithCountsAsync();
        var viewModels = categories
            .Select(c => new AdminCategoryListItemViewModel
            {
                Id = c.Id,
                Name = c.Name,
                ProductCount = c.ProductCount
            })
            .ToList();

        return View(viewModels);
    }

    [HttpGet]
    public IActionResult CreateCategory()
    {
        return View(new CategoryFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateCategory(CategoryFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string trimmedName = (model.Name ?? string.Empty).Trim();
        model.Name = trimmedName;

        var result = await _categoryService.CreateAsync(trimmedName);
        if (!result.Success)
        {
            ModelState.AddModelError(nameof(model.Name), result.ErrorMessage ?? "Unable to create category.");
            return View(model);
        }

        TempData["Success"] = $"Category \"{trimmedName}\" created.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> EditCategory(int id)
    {
        var category = await _categoryService.GetByIdAsync(id);
        if (category is null)
        {
            return NotFound();
        }

        var viewModel = new CategoryFormViewModel
        {
            Id = category.Id,
            Name = category.Name
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditCategory(int id, CategoryFormViewModel model)
    {
        if (model.Id != 0 && id != model.Id)
        {
            return BadRequest();
        }

        model.Id = id;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        string trimmedName = (model.Name ?? string.Empty).Trim();
        model.Name = trimmedName;

        var result = await _categoryService.UpdateAsync(id, trimmedName);
        if (!result.Success)
        {
            if (string.Equals(result.ErrorMessage, "Category not found.", StringComparison.Ordinal))
            {
                return NotFound();
            }

            ModelState.AddModelError(nameof(model.Name), result.ErrorMessage ?? "Unable to update category.");
            return View(model);
        }

        TempData["Success"] = $"Category \"{trimmedName}\" updated.";
        return RedirectToAction(nameof(Categories));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var result = await _categoryService.DeleteAsync(id);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Category not found.";
        }
        else
        {
            TempData["Success"] = "Category deleted.";
        }

        return RedirectToAction(nameof(Categories));
    }

    [HttpGet]
    public async Task<IActionResult> Products(string? searchQuery, int page = 1)
    {
        string? normalizedQuery = NormalizeSearchQuery(searchQuery);
        page = Math.Max(1, page);

        int pageSize = _configuration.GetValue("AdminPageSize", 15);
        int lowStockThreshold = _configuration.GetValue("LowStockThreshold", 5);

        var pagedProducts = await _productService.ListAdminAsync(normalizedQuery, page);
        if (pagedProducts.TotalPages > 0 && page > pagedProducts.TotalPages)
        {
            page = pagedProducts.TotalPages;
            pagedProducts = await _productService.ListAdminAsync(normalizedQuery, page);
        }

        var routeValues = new Dictionary<string, string?>();
        if (!string.IsNullOrEmpty(normalizedQuery))
        {
            routeValues["searchQuery"] = normalizedQuery;
        }

        var viewModel = new AdminProductListViewModel
        {
            Products = pagedProducts.Items
                .Select(p => new AdminProductListItemViewModel
                {
                    Id = p.Id,
                    Name = p.Name,
                    CategoryName = p.Category?.Name ?? string.Empty,
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    ImageUrl = string.IsNullOrWhiteSpace(p.ImageUrl) ? PlaceholderImageUrl : p.ImageUrl,
                    IsFeatured = p.IsFeatured,
                    IsActive = p.IsActive
                })
                .ToList(),
            SearchQuery = normalizedQuery,
            LowStockThreshold = lowStockThreshold,
            TotalCount = pagedProducts.TotalCount,
            Pagination = new PaginationViewModel
            {
                CurrentPage = pagedProducts.TotalPages == 0 ? 1 : page,
                TotalPages = pagedProducts.TotalPages,
                TotalItems = pagedProducts.TotalCount,
                PageSize = pagedProducts.PageSize > 0 ? pagedProducts.PageSize : pageSize,
                Action = nameof(Products),
                Controller = "Admin",
                RouteValues = routeValues
            }
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id, string? searchQuery, int page = 1)
    {
        bool found = await _productService.DeactivateAsync(id);
        if (!found)
        {
            TempData["Error"] = "Product not found.";
        }
        else
        {
            TempData["Success"] = "Product deactivated. It is now hidden from the storefront.";
        }

        string? normalizedQuery = NormalizeSearchQuery(searchQuery);
        return RedirectToAction(nameof(Products), new
        {
            searchQuery = normalizedQuery,
            page = page > 1 ? (int?)page : null
        });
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
}
