using MHMart.Models;

namespace MHMart.ViewModels;

public class NavbarViewModel
{
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public int CartItemCount { get; set; }
    public string? SearchQuery { get; set; }
}
