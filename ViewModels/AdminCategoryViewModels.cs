using System.ComponentModel.DataAnnotations;

namespace MHMart.ViewModels;

public class AdminCategoryListItemViewModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int ProductCount { get; set; }
}

public class CategoryFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(60, MinimumLength = 2, ErrorMessage = "Category name must be between 2 and 60 characters.")]
    [Display(Name = "Category Name")]
    public string Name { get; set; } = string.Empty;
}
