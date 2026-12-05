using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.ViewComponents;

public class NavbarViewComponent : ViewComponent
{
    private readonly ICategoryService _categoryService;
    private readonly ICartService _cartService;

    public NavbarViewComponent(ICategoryService categoryService, ICartService cartService)
    {
        _categoryService = categoryService;
        _cartService = cartService;
    }

    public async Task<IViewComponentResult> InvokeAsync()
    {
        var categories = await _categoryService.GetAllAsync();
        var cartItemCount = _cartService.GetItemCount();
        var searchQuery = HttpContext.Request.Query["searchQuery"].ToString().Trim();

        var model = new NavbarViewModel
        {
            Categories = categories,
            CartItemCount = cartItemCount,
            SearchQuery = string.IsNullOrEmpty(searchQuery) ? null : searchQuery
        };

        return View(model);
    }
}
