using MHMart.Models;

namespace MHMart.ViewModels;

public class ProductCardViewModel
{
    public required Product Product { get; set; }
    public int LowStockThreshold { get; set; } = 5;
}
