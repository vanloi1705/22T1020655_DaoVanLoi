using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Partner;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class SupplierController : Controller
    {
        private const string SUPPLIER_SEARCH = "SupplierSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SUPPLIER_SEARCH)
                        ?? new PaginationSearchInput { Page = 1, PageSize = ApplicationContext.PageSize, SearchValue = "" };
            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListSuppliersAsync(input);
            ApplicationContext.SetSessionData(SUPPLIER_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhà cung cấp";
            return View("Edit", new Supplier { SupplierID = 0 });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhà cung cấp";
            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Supplier data)
        {
            ViewBag.Title = data.SupplierID == 0 ? "Bổ sung nhà cung cấp" : "Cập nhật nhà cung cấp";

            data.SupplierName = data.SupplierName?.Trim() ?? "";
            data.ContactName = string.IsNullOrWhiteSpace(data.ContactName) ? data.SupplierName : data.ContactName.Trim();
            data.Phone = data.Phone?.Trim() ?? "";
            data.Email = data.Email?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.Province = data.Province?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(data.SupplierName))
                ModelState.AddModelError(nameof(data.SupplierName), "Vui lòng nhập tên nhà cung cấp");
            if (string.IsNullOrWhiteSpace(data.Phone))
                ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email");
            if (string.IsNullOrWhiteSpace(data.Province))
                ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

            var allSuppliers = await PartnerDataService.ListSuppliersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 10000,
                SearchValue = ""
            });

            bool duplicatedName = allSuppliers.DataItems.Any(x => x.SupplierID != data.SupplierID
                && string.Equals((x.SupplierName ?? "").Trim(), data.SupplierName, StringComparison.OrdinalIgnoreCase));
            bool duplicatedPhone = !string.IsNullOrWhiteSpace(data.Phone) && allSuppliers.DataItems.Any(x => x.SupplierID != data.SupplierID
                && string.Equals((x.Phone ?? "").Trim(), data.Phone, StringComparison.OrdinalIgnoreCase));
            bool duplicatedEmail = !string.IsNullOrWhiteSpace(data.Email) && allSuppliers.DataItems.Any(x => x.SupplierID != data.SupplierID
                && string.Equals((x.Email ?? "").Trim(), data.Email, StringComparison.OrdinalIgnoreCase));

            if (duplicatedName)
                ModelState.AddModelError(nameof(data.SupplierName), "Tên nhà cung cấp đã tồn tại.");
            if (duplicatedPhone)
                ModelState.AddModelError(nameof(data.Phone), "Số điện thoại đã tồn tại.");
            if (duplicatedEmail)
                ModelState.AddModelError(nameof(data.Email), "Email đã tồn tại.");

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (data.SupplierID == 0)
                    await PartnerDataService.AddSupplierAsync(data);
                else
                    await PartnerDataService.UpdateSupplierAsync(data);

                TempData["SuccessMessage"] = data.SupplierID == 0 ? "Đã bổ sung nhà cung cấp." : "Đã cập nhật nhà cung cấp.";
                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống tạm thời đang bận, vui lòng thử lại sau");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await PartnerDataService.DeleteSupplierAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? "Đã xóa nhà cung cấp."
                    : "Nhà cung cấp đang được sử dụng nên không thể xóa.";
                return RedirectToAction(nameof(Index));
            }

            var model = await PartnerDataService.GetSupplierAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            ViewBag.CanDelete = !await PartnerDataService.IsUsedSupplierAsync(id);
            return View(model);
        }
    }
}