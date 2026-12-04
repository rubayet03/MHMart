using MHMart.Data;
using MHMart.Models;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace MHMart.Services;

public class CategoryService : ICategoryService
{
    private const string DuplicateCategoryMessage = "A category with this name already exists.";

    private readonly ApplicationDbContext _db;

    public CategoryService(ApplicationDbContext db)
    {
        _db = db;
    }

    public async Task<List<CategoryListItemDto>> GetAllWithCountsAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryListItemDto(c.Id, c.Name, c.Products.Count))
            .ToListAsync();
    }

    public async Task<List<Category>> GetAllAsync()
    {
        return await _db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync();
    }

    public async Task<Category?> GetByIdAsync(int id)
    {
        return await _db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<ServiceResult> CreateAsync(string name)
    {
        var (trimmed, validationError) = await ValidateNameAsync(name, excludeId: 0);
        if (validationError is not null)
            return new ServiceResult(false, validationError);

        _db.Categories.Add(new Category { Name = trimmed });
        return await SaveWithUniqueCheckAsync();
    }

    public async Task<ServiceResult> UpdateAsync(int id, string name)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null)
            return new ServiceResult(false, "Category not found.");

        var (trimmed, validationError) = await ValidateNameAsync(name, excludeId: id);
        if (validationError is not null)
            return new ServiceResult(false, validationError);

        category.Name = trimmed;
        return await SaveWithUniqueCheckAsync();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var category = await _db.Categories.FindAsync(id);
        if (category is null)
            return new ServiceResult(false, "Category not found.");

        var count = await _db.Products.CountAsync(p => p.CategoryId == id);
        if (count > 0)
            return new ServiceResult(false, $"Category has {count} products. Reassign or remove them first.");

        _db.Categories.Remove(category);
        await _db.SaveChangesAsync();
        return new ServiceResult(true);
    }

    private async Task<(string TrimmedName, string? ErrorMessage)> ValidateNameAsync(string name, int excludeId)
    {
        var trimmed = (name ?? string.Empty).Trim();
        if (trimmed.Length < 2 || trimmed.Length > 60)
            return (trimmed, "Category name must be between 2 and 60 characters.");

        var exists = await _db.Categories.AnyAsync(c =>
            c.Name.ToLower() == trimmed.ToLower() && c.Id != excludeId);

        return exists
            ? (trimmed, DuplicateCategoryMessage)
            : (trimmed, null);
    }

    private async Task<ServiceResult> SaveWithUniqueCheckAsync()
    {
        try
        {
            await _db.SaveChangesAsync();
            return new ServiceResult(true);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UX_Categories_Name_Lower" })
        {
            return new ServiceResult(false, DuplicateCategoryMessage);
        }
    }
}
