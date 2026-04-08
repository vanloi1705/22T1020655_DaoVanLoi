using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Catalog;
using SV22T1020655.Models.Common;
using SV22T1020655.Shop.Models;

namespace SV22T1020655.Shop.Controllers
{
    public class ProductController : Controller
    {
        private const int PAGE_SIZE = 12;

        public async Task<IActionResult> Index(int categoryID = 0, string searchValue = "", decimal minPrice = 0, decimal maxPrice = 0, int page = 1)
        {
            var result = await CatalogDataService.ListProductsAsync(new ProductSearchInput
            {
                Page = page,
                PageSize = PAGE_SIZE,
                SearchValue = searchValue ?? "",
                CategoryID = categoryID,
                MinPrice = minPrice,
                MaxPrice = maxPrice
            });

            var categories = (await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 100,
                SearchValue = ""
            })).DataItems;

            var model = new ProductListViewModel
            {
                CategoryID = categoryID,
                SearchValue = searchValue ?? "",
                MinPrice = minPrice,
                MaxPrice = maxPrice,
                Categories = categories,
                Products = result
            };

            return View(model);
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await CatalogDataService.GetProductAsync(id);
            if (product == null) return RedirectToAction("Index");

            ViewBag.Attributes = await CatalogDataService.ListAttributesAsync(id);
            ViewBag.Photos = await CatalogDataService.ListPhotosAsync(id);
            return View(product);
        }
    }
}
