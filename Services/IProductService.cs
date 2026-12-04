using MHMart.Models;
using Microsoft.AspNetCore.Http;

namespace MHMart.Services;

public record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => Page > 1;
    public bool HasNextPage => Page < TotalPages;
}

public class ProductSaveRequest
{
    public int? Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public string? ImageUrl { get; set; }
    public IFormFile? ImageFile { get; set; }
}

public record ProductSaveResult(bool Success, int? ProductId = null, string? ErrorMessage = null);

public interface IProductService
{
    Task<List<Product>> GetFeaturedAsync(int count = 8);
    Task<PagedResult<Product>> SearchAsync(string? query, int? categoryId, string? sort, int page = 1);
    Task<Product?> GetByIdAsync(int id, bool includeInactive = false);
    Task<PagedResult<Product>> ListAdminAsync(string? searchQuery, int page = 1);
    Task<ProductSaveResult> CreateAsync(ProductSaveRequest request);
    Task<ProductSaveResult> UpdateAsync(ProductSaveRequest request);
    Task<bool> DeactivateAsync(int id);
}