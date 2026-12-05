using System.Diagnostics;
using MHMart.Models;
using MHMart.Services;
using MHMart.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace MHMart.Controllers
{
    public class HomeController : Controller
    {
        private readonly IProductService _productService;
        private readonly ICategoryService _categoryService;
        private readonly IConfiguration _configuration;

        public HomeController(
            IProductService productService,
            ICategoryService categoryService,
            IConfiguration configuration)
        {
            _productService = productService;
            _categoryService = categoryService;
            _configuration = configuration;
        }

        public async Task<IActionResult> Index()
        {
            var featuredProducts = await _productService.GetFeaturedAsync(8);
            var categories = await _categoryService.GetAllAsync();

            var viewModel = new HomeViewModel
            {
                FeaturedProducts = featuredProducts,
                Categories = categories,
                LowStockThreshold = _configuration.GetValue<int>("LowStockThreshold", 5),
                InsideDhakaFee = _configuration.GetValue<decimal>("DeliveryFees:InsideDhaka", 60),
                OutsideDhakaFee = _configuration.GetValue<decimal>("DeliveryFees:OutsideDhaka", 120)
            };

            return View(viewModel);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
