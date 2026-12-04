using MHMart.Data;
using MHMart.Models;
using Microsoft.EntityFrameworkCore;

namespace MHMart.Services;

public class ProductService : IProductService
{
    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    private static readonly HashSet<string> AllowedContentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "image/jpeg", "image/png", "image/webp"
    };

    private const long MaxImageBytes = 2 * 1024 * 1024; // 2 MB

    private readonly ApplicationDbContext _db;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public ProductService(
        ApplicationDbContext db,
        IConfiguration config,
        IWebHostEnvironment env)
    {
        _db = db;
        _config = config;
        _env = env;
    }

    public async Task<List<Product>> GetFeaturedAsync(int count = 8)
    {
        return await _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.IsFeatured)
            .OrderByDescending(p => p.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<PagedResult<Product>> SearchAsync(
        string? query,
        int? categoryId,
        string? sort,
        int page = 1)
    {
        int pageSize = _config.GetValue("StorefrontPageSize", 12);
        page = Math.Max(1, page);

        IQueryable<Product> q = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive);

        if (categoryId.HasValue && categoryId.Value > 0)
        {
            q = q.Where(p => p.CategoryId == categoryId.Value);
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            string trimmed = query.Trim();
            if (trimmed.Length > 100)
                trimmed = trimmed[..100];

            string pattern = $"%{EscapeLikePattern(trimmed)}%";
            q = q.Where(p =>
                EF.Functions.ILike(p.Name, pattern, "\\") ||
                (p.Description != null && EF.Functions.ILike(p.Description, pattern, "\\")));
        }

        q = (sort?.Trim().ToLowerInvariant()) switch
        {
            "price_asc" => q.OrderBy(p => p.Price).ThenByDescending(p => p.CreatedAt),
            "price_desc" => q.OrderByDescending(p => p.Price).ThenByDescending(p => p.CreatedAt),
            "name_asc" => q.OrderBy(p => p.Name),
            _ => q.OrderByDescending(p => p.CreatedAt) // "newest" default
        };

        int totalCount = await q.CountAsync();
        List<Product> items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    public async Task<Product?> GetByIdAsync(int id, bool includeInactive = false)
    {
        IQueryable<Product> q = _db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.Id == id);

        if (!includeInactive)
        {
            q = q.Where(p => p.IsActive);
        }

        return await q.FirstOrDefaultAsync();
    }

    public async Task<PagedResult<Product>> ListAdminAsync(string? searchQuery, int page = 1)
    {
        int pageSize = _config.GetValue("AdminPageSize", 15);
        page = Math.Max(1, page);

        IQueryable<Product> q = _db.Products
            .AsNoTracking()
            .Include(p => p.Category);

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            string trimmed = searchQuery.Trim();
            if (trimmed.Length > 100)
                trimmed = trimmed[..100];

            string pattern = $"%{EscapeLikePattern(trimmed)}%";
            q = q.Where(p => EF.Functions.ILike(p.Name, pattern, "\\"));
        }

        q = q.OrderByDescending(p => p.CreatedAt);

        int totalCount = await q.CountAsync();
        List<Product> items = await q
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<Product>(items, totalCount, page, pageSize);
    }

    public async Task<ProductSaveResult> CreateAsync(ProductSaveRequest request)
    {
        if (ValidateSaveRequest(request) is string validationError)
            return new ProductSaveResult(false, ErrorMessage: validationError);

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return new ProductSaveResult(false, ErrorMessage: "Selected category does not exist.");

        var (imageSuccess, resolvedImageUrl, imageError, isNewUpload) = await ResolveImageAsync(request);
        if (!imageSuccess)
            return new ProductSaveResult(false, ErrorMessage: imageError);

        var product = new Product
        {
            Name = request.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim(),
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CategoryId = request.CategoryId,
            IsFeatured = request.IsFeatured,
            IsActive = request.IsActive,
            ImageUrl = resolvedImageUrl,
            CreatedAt = DateTimeOffset.UtcNow
        };

        _db.Products.Add(product);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch
        {
            if (isNewUpload)
                DeleteUploadedFileIfOwned(resolvedImageUrl);
            throw;
        }

        return new ProductSaveResult(true, ProductId: product.Id);
    }

    public async Task<ProductSaveResult> UpdateAsync(ProductSaveRequest request)
    {
        if (ValidateSaveRequest(request) is string validationError)
            return new ProductSaveResult(false, ErrorMessage: validationError);

        if (!request.Id.HasValue)
            return new ProductSaveResult(false, ErrorMessage: "Product ID is required.");

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == request.Id.Value);
        if (product is null)
            return new ProductSaveResult(false, ErrorMessage: "Product not found.");

        if (!await _db.Categories.AnyAsync(c => c.Id == request.CategoryId))
            return new ProductSaveResult(false, ErrorMessage: "Selected category does not exist.");

        string? oldImageUrl = product.ImageUrl;
        var (imageSuccess, resolvedImageUrl, imageError, isNewUpload) = await ResolveImageAsync(request);
        if (!imageSuccess)
            return new ProductSaveResult(false, ErrorMessage: imageError);

        product.Name = request.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.CategoryId = request.CategoryId;
        product.IsFeatured = request.IsFeatured;
        product.IsActive = request.IsActive;
        product.ImageUrl = resolvedImageUrl;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (isNewUpload)
                DeleteUploadedFileIfOwned(resolvedImageUrl);
            return new ProductSaveResult(false, ErrorMessage: "Product was modified by another user. Reload and try again.");
        }
        catch
        {
            if (isNewUpload)
                DeleteUploadedFileIfOwned(resolvedImageUrl);
            throw;
        }

        // Delete old uploaded file only after DB save succeeds and URL changed
        if (!string.Equals(oldImageUrl, resolvedImageUrl, StringComparison.OrdinalIgnoreCase))
        {
            DeleteUploadedFileIfOwned(oldImageUrl);
        }

        return new ProductSaveResult(true, ProductId: product.Id);
    }

    public async Task<bool> DeactivateAsync(int id)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return false;

        if (!product.IsActive)
            return true;

        product.IsActive = false;
        await _db.SaveChangesAsync();
        return true;
    }

    private static string? ValidateSaveRequest(ProductSaveRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name))
            return "Product name is required.";

        string trimmedName = request.Name.Trim();
        if (trimmedName.Length < 2 || trimmedName.Length > 150)
            return "Product name must be between 2 and 150 characters.";

        if (request.Description is not null && request.Description.Trim().Length > 1000)
            return "Product description must not exceed 1000 characters.";

        if (request.Price <= 0 || request.Price > 1_000_000m)
            return "Price must be greater than 0 and at most 1,000,000.";

        if (request.StockQuantity < 0 || request.StockQuantity > 100_000)
            return "Stock quantity must be between 0 and 100,000.";

        return null;
    }

    private async Task<(bool Success, string? Url, string? Error, bool IsNewUpload)> ResolveImageAsync(
        ProductSaveRequest request)
    {
        // Upload wins if both upload and URL are provided
        if (request.ImageFile is { Length: > 0 } file)
        {
            if (file.Length > MaxImageBytes)
                return (false, null, "Image file size must not exceed 2 MB.", false);

            string ext = Path.GetExtension(file.FileName);
            if (string.IsNullOrWhiteSpace(ext) || !AllowedExtensions.Contains(ext))
                return (false, null, "Only .jpg, .jpeg, .png, and .webp images are allowed.", false);

            if (string.IsNullOrWhiteSpace(file.ContentType) || !AllowedContentTypes.Contains(file.ContentType))
                return (false, null, "Invalid image content type.", false);

            string webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
            string uploadDir = Path.Combine(webRoot, "images", "products");
            Directory.CreateDirectory(uploadDir);

            string fileName = $"{Guid.NewGuid():N}{ext.ToLowerInvariant()}";
            string fullPath = Path.Combine(uploadDir, fileName);

            await using var stream = new FileStream(fullPath, FileMode.Create);
            await file.CopyToAsync(stream);

            return (true, $"/images/products/{fileName}", null, true);
        }

        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
        {
            string trimmedUrl = request.ImageUrl.Trim();
            bool isValid =
                trimmedUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase) ||
                trimmedUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                trimmedUrl.StartsWith("/", StringComparison.Ordinal);

            if (!isValid)
                return (false, null, "Image URL must start with http://, https://, or /.", false);

            return (true, trimmedUrl, null, false);
        }

        return (true, null, null, false);
    }

    private void DeleteUploadedFileIfOwned(string? imageUrl)
    {
        if (string.IsNullOrWhiteSpace(imageUrl))
            return;

        // Only delete admin-uploaded files directly in /images/products/ (never touch /seed/ or placeholder.jpg)
        if (!imageUrl.StartsWith("/images/products/", StringComparison.OrdinalIgnoreCase) ||
            imageUrl.StartsWith("/images/products/seed/", StringComparison.OrdinalIgnoreCase) ||
            imageUrl.Equals("/images/products/placeholder.jpg", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        string webRoot = _env.WebRootPath ?? Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
        string relativePath = imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        string fullPath = Path.Combine(webRoot, relativePath);

        if (File.Exists(fullPath))
        {
            File.Delete(fullPath);
        }
    }

    private static string EscapeLikePattern(string input) =>
        input.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_");
}