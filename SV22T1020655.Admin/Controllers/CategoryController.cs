using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Catalog;
using SV22T1020655.Models.Common;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class CategoryController : Controller
    {
        private const string CATEGORY_SEARCH = "CategorySearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CATEGORY_SEARCH)
                        ?? new PaginationSearchInput { Page = 1, PageSize = ApplicationContext.PageSize, SearchValue = "" };
            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await CatalogDataService.ListCategoriesAsync(input);
            ApplicationContext.SetSessionData(CATEGORY_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung loại hàng";
            return View("Edit", new Category { CategoryID = 0 });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật loại hàng";
            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Category data)
        {
            ViewBag.Title = data.CategoryID == 0 ? "Bổ sung loại hàng" : "Cập nhật loại hàng";

            data.CategoryName = data.CategoryName?.Trim() ?? "";
            data.Description = data.Description?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(data.CategoryName))
                ModelState.AddModelError(nameof(data.CategoryName), "Vui lòng nhập tên loại hàng");

            var allCategories = await CatalogDataService.ListCategoriesAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 10000,
                SearchValue = ""
            });

            if (allCategories.DataItems.Any(x => x.CategoryID != data.CategoryID
                && string.Equals((x.CategoryName ?? "").Trim(), data.CategoryName, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(data.CategoryName), "Loại hàng này đã tồn tại.");
            }

            if (!ModelState.IsValid)
                return View("Edit", data);

            if (string.IsNullOrWhiteSpace(data.Description))
                data.Description = data.CategoryName;

            try
            {
                if (data.CategoryID == 0)
                    await CatalogDataService.AddCategoryAsync(data);
                else
                    await CatalogDataService.UpdateCategoryAsync(data);

                TempData["SuccessMessage"] = data.CategoryID == 0 ? "Đã bổ sung loại hàng." : "Đã cập nhật loại hàng.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau !");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteCategoryAsync(id);
                return RedirectToAction(nameof(Index));
            }

            var model = await CatalogDataService.GetCategoryAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));

            ViewBag.CanDelete = !await CatalogDataService.IsUsedCategoryAsync(id);
            return View(model);
        }
    }
}