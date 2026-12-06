using MHMart.Models.Enums;
using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace MHMart.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private const string PlaceholderImageUrl = "/images/products/placeholder.jpg";
    private const long MaxProductImageBytes = 2 * 1024 * 1024;
    private static readonly TimeSpan BdOffset = TimeSpan.FromHours(6);
    private static readonly HashSet<string> AllowedPeriods = new(StringComparer.Ordinal)
    {
        "weekly",
        "monthly",
        "yearly"
    };
    private static readonly HashSet<string> AllowedImageExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };
    private static readonly HashSet<string> AllowedImageContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private readonly IAnalyticsService _analyticsService;
    private readonly ICategoryService _categoryService;
    private readonly IProductService _productService;
    private readonly IOrderService _orderService;
    private readonly IConfiguration _configuration;

    public AdminController(
        IAnalyticsService analyticsService,
        ICategoryService categoryService,
        IProductService productService,
        IOrderService orderService,
        IConfiguration configuration)
    {
        _analyticsService = analyticsService;
        _categoryService = categoryService;
        _productService = productService;
        _orderService = orderService;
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

    [HttpGet]
    public async Task<IActionResult> CreateProduct()
    {
        var model = new AdminProductFormViewModel
        {
            IsActive = true
        };
        await PopulateCategoriesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateProduct(AdminProductFormViewModel model)
    {
        ValidateImageInputs(model);

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model);
            return View(model);
        }

        string trimmedName = (model.Name ?? string.Empty).Trim();
        var request = BuildProductSaveRequest(model, id: null, trimmedName);
        var result = await _productService.CreateAsync(request);

        if (!result.Success)
        {
            AddProductSaveError(result.ErrorMessage ?? "Unable to create product.");
            await PopulateCategoriesAsync(model);
            return View(model);
        }

        TempData["Success"] = $"Product \"{trimmedName}\" created.";
        return RedirectToAction(nameof(Products));
    }

    [HttpGet]
    public async Task<IActionResult> EditProduct(int id)
    {
        var product = await _productService.GetByIdAsync(id, includeInactive: true);
        if (product is null)
        {
            return NotFound();
        }

        var model = new AdminProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Description = product.Description,
            Price = product.Price,
            StockQuantity = product.StockQuantity,
            CategoryId = product.CategoryId,
            IsFeatured = product.IsFeatured,
            IsActive = product.IsActive,
            ImageUrl = product.ImageUrl,
            ExistingImageUrl = product.ImageUrl
        };

        await PopulateCategoriesAsync(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditProduct(int id, AdminProductFormViewModel model)
    {
        if (model.Id != 0 && id != model.Id)
        {
            return BadRequest();
        }

        model.Id = id;
        ValidateImageInputs(model);

        if (!ModelState.IsValid)
        {
            await PopulateCategoriesAsync(model);
            return View(model);
        }

        string trimmedName = (model.Name ?? string.Empty).Trim();
        var request = BuildProductSaveRequest(model, id: id, trimmedName);

        ProductSaveResult result;
        try
        {
            result = await _productService.UpdateAsync(request);
        }
        catch (DbUpdateConcurrencyException)
        {
            TempData["Error"] = "Product was modified by another user. Reload and try again.";
            return RedirectToAction(nameof(EditProduct), new { id });
        }

        if (!result.Success)
        {
            string errorMessage = result.ErrorMessage ?? "Unable to update product.";

            if (string.Equals(errorMessage, "Product not found.", StringComparison.Ordinal))
            {
                return NotFound();
            }

            if (errorMessage.Contains("modified by another user", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = errorMessage;
                return RedirectToAction(nameof(EditProduct), new { id });
            }

            AddProductSaveError(errorMessage);
            await PopulateCategoriesAsync(model);
            return View(model);
        }

        TempData["Success"] = $"Product \"{trimmedName}\" updated.";
        return RedirectToAction(nameof(Products));
    }

    private async Task PopulateCategoriesAsync(AdminProductFormViewModel model)
    {
        var categories = await _categoryService.GetAllAsync();
        model.Categories = categories
            .Select(c => new SelectListItem
            {
                Value = c.Id.ToString(),
                Text = c.Name,
                Selected = c.Id == model.CategoryId
            })
            .ToList();
    }

    private void ValidateImageInputs(AdminProductFormViewModel model)
    {
        if (model.ImageFile is { Length: > 0 } file)
        {
            if (file.Length > MaxProductImageBytes)
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Image file size must not exceed 2 MB.");
            }

            string ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedImageExtensions.Contains(ext))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Only .jpg, .jpeg, .png, and .webp images are allowed.");
            }

            if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedImageContentTypes.Contains(file.ContentType))
            {
                ModelState.AddModelError(nameof(model.ImageFile), "Invalid image content type.");
            }
        }

        if (!string.IsNullOrWhiteSpace(model.ImageUrl))
        {
            string trimmedUrl = model.ImageUrl.Trim();
            bool isValidScheme =
                trimmedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                trimmedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmedUrl.StartsWith("/", StringComparison.Ordinal);

            if (!isValidScheme)
            {
                ModelState.AddModelError(nameof(model.ImageUrl), "Image URL must start with http://, https://, or /.");
            }
        }
    }

    private static ProductSaveRequest BuildProductSaveRequest(
        AdminProductFormViewModel model,
        int? id,
        string trimmedName) => new()
        {
            Id = id,
            Name = trimmedName,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Price = model.Price,
            StockQuantity = model.StockQuantity,
            CategoryId = model.CategoryId,
            IsFeatured = model.IsFeatured,
            IsActive = model.IsActive,
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? null : model.ImageUrl.Trim(),
            ImageFile = model.ImageFile
        };

    private void AddProductSaveError(string errorMessage)
    {
        if (errorMessage.Contains("category", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(AdminProductFormViewModel.CategoryId), errorMessage);
        }
        else if (errorMessage.Contains("Image URL", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(AdminProductFormViewModel.ImageUrl), errorMessage);
        }
        else if (errorMessage.Contains("image", StringComparison.OrdinalIgnoreCase) ||
                 errorMessage.Contains(".jpg", StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(nameof(AdminProductFormViewModel.ImageFile), errorMessage);
        }
        else
        {
            ModelState.AddModelError(string.Empty, errorMessage);
        }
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

    [HttpGet]
    public async Task<IActionResult> Orders(OrderStatus? status, string? orderId, int page = 1)
    {
        OrderStatus? normalizedStatus = status.HasValue && Enum.IsDefined(status.Value)
            ? status
            : null;

        string? normalizedOrderSearch = string.IsNullOrWhiteSpace(orderId) ? null : orderId.Trim();
        if (normalizedOrderSearch is { Length: > 50 })
        {
            normalizedOrderSearch = normalizedOrderSearch[..50];
        }

        string? serviceOrderIdQuery = null;
        if (normalizedOrderSearch is not null)
        {
            string candidate = normalizedOrderSearch.StartsWith("MH-", StringComparison.OrdinalIgnoreCase)
                ? normalizedOrderSearch[3..].Trim()
                : normalizedOrderSearch;

            int parsedOrderId = int.TryParse(candidate, out int id) && id > 0 ? id : -1;
            serviceOrderIdQuery = parsedOrderId.ToString();
        }

        page = Math.Max(1, page);
        int pageSize = _configuration.GetValue("AdminPageSize", 15);

        var pagedOrders = await _orderService.GetOrdersAsync(normalizedStatus, serviceOrderIdQuery, page);
        if (pagedOrders.TotalPages > 0 && page > pagedOrders.TotalPages)
        {
            page = pagedOrders.TotalPages;
            pagedOrders = await _orderService.GetOrdersAsync(normalizedStatus, serviceOrderIdQuery, page);
        }

        var routeValues = new Dictionary<string, string?>();
        if (normalizedStatus.HasValue)
        {
            routeValues["status"] = normalizedStatus.Value.ToString();
        }
        if (!string.IsNullOrEmpty(normalizedOrderSearch))
        {
            routeValues["orderId"] = normalizedOrderSearch;
        }

        var viewModel = new AdminOrderListViewModel
        {
            Orders = pagedOrders.Items
                .Select(order => new AdminOrderListItemViewModel
                {
                    Id = order.Id,
                    CustomerName = !string.IsNullOrWhiteSpace(order.User?.FullName)
                        ? order.User.FullName
                        : order.ShippingName,
                    OrderDateUtc6 = order.OrderDate.ToOffset(BdOffset),
                    DeliveryZone = order.DeliveryZone,
                    GrandTotal = order.GrandTotal,
                    Status = order.Status
                })
                .ToList(),
            SelectedStatus = normalizedStatus,
            OrderSearch = normalizedOrderSearch,
            TotalCount = pagedOrders.TotalCount,
            Pagination = new PaginationViewModel
            {
                CurrentPage = pagedOrders.TotalPages == 0 ? 1 : page,
                TotalPages = pagedOrders.TotalPages,
                TotalItems = pagedOrders.TotalCount,
                PageSize = pagedOrders.PageSize > 0 ? pagedOrders.PageSize : pageSize,
                Action = nameof(Orders),
                Controller = "Admin",
                RouteValues = routeValues
            }
        };

        return View(viewModel);
    }

    [HttpGet]
    public async Task<IActionResult> OrderDetails(int id)
    {
        var order = await _orderService.GetOrderDetailsAsync(id);
        if (order is null)
        {
            return NotFound();
        }

        var viewModel = new AdminOrderDetailsViewModel
        {
            Id = order.Id,
            OrderDateUtc6 = order.OrderDate.ToOffset(BdOffset),
            UpdatedAtUtc6 = order.UpdatedAt?.ToOffset(BdOffset),
            Status = order.Status,
            AllowedNextStatuses = OrderStatusRules.AllowedNext(order.Status),
            CustomerName = !string.IsNullOrWhiteSpace(order.User?.FullName)
                ? order.User.FullName
                : order.ShippingName,
            CustomerEmail = order.User?.Email ?? string.Empty,
            ShippingName = order.ShippingName,
            ShippingPhone = order.ShippingPhone,
            ShippingAddress = order.ShippingAddress,
            DeliveryZone = order.DeliveryZone,
            PaymentMethod = order.PaymentMethod,
            SubTotal = order.SubTotal,
            DeliveryFee = order.DeliveryFee,
            GrandTotal = order.GrandTotal,
            Items = order.OrderItems
                .Select(item => new AdminOrderDetailItemViewModel
                {
                    ProductName = item.ProductName,
                    UnitPrice = item.UnitPrice,
                    Quantity = item.Quantity,
                    LineTotal = item.LineTotal
                })
                .ToList()
        };

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateOrderStatus(int orderId, OrderStatus newStatus)
    {
        if (!Enum.IsDefined(newStatus))
        {
            TempData["Error"] = "Invalid order status.";
            return RedirectToAction(nameof(OrderDetails), new { id = orderId });
        }

        var result = await _orderService.UpdateStatusAsync(orderId, newStatus);
        if (!result.Success)
        {
            TempData["Error"] = result.ErrorMessage ?? "Unable to update order status.";
        }
        else
        {
            TempData["Success"] = newStatus == OrderStatus.Cancelled
                ? $"Order MH-{orderId:D6} cancelled and stock restored."
                : $"Order MH-{orderId:D6} updated to {newStatus}.";
        }

        return RedirectToAction(nameof(OrderDetails), new { id = orderId });
    }
}
