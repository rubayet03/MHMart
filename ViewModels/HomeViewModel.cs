using MHMart.Models;

namespace MHMart.ViewModels;

public class HomeViewModel
{
    public IReadOnlyList<Product> FeaturedProducts { get; set; } = [];
    public IReadOnlyList<Category> Categories { get; set; } = [];
    public int LowStockThreshold { get; set; } = 5;
    public decimal InsideDhakaFee { get; set; } = 60;
    public decimal OutsideDhakaFee { get; set; } = 120;
}
