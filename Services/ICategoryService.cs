using MHMart.Models;

namespace MHMart.Services;

public record CategoryListItemDto(int Id, string Name, int ProductCount);

public record ServiceResult(bool Success, string? ErrorMessage = null);

public interface ICategoryService
{
    Task<List<CategoryListItemDto>> GetAllWithCountsAsync();
    Task<List<Category>> GetAllAsync();
    Task<Category?> GetByIdAsync(int id);
    Task<ServiceResult> CreateAsync(string name);
    Task<ServiceResult> UpdateAsync(int id, string name);
    Task<ServiceResult> DeleteAsync(int id);
}
