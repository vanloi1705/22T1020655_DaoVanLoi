using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Partner;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class ShipperController : Controller
    {
        private const string SHIPPER_SEARCH = "ShipperSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(SHIPPER_SEARCH);

            if (input == null)
                input = new PaginationSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListShippersAsync(input);
            ApplicationContext.SetSessionData(SHIPPER_SEARCH, input);

            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung người giao hàng";
            return View("Edit", new Shipper() { ShipperID = 0 });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin người giao hàng";
            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Shipper data)
        {
            try
            {
                ViewBag.Title = data.ShipperID == 0 ? "Bổ sung người giao hàng" : "Cập nhật thông tin người giao hàng";

                data.ShipperName = data.ShipperName?.Trim() ?? "";
                data.Phone = data.Phone?.Trim() ?? "";

                if (string.IsNullOrWhiteSpace(data.ShipperName))
                    ModelState.AddModelError(nameof(data.ShipperName), "Vui lòng nhập tên người giao hàng");
                if (string.IsNullOrWhiteSpace(data.Phone))
                    ModelState.AddModelError(nameof(data.Phone), "Vui lòng nhập số điện thoại");

                var allShippers = await PartnerDataService.ListShippersAsync(new PaginationSearchInput
                {
                    Page = 1,
                    PageSize = 10000,
                    SearchValue = ""
                });

                bool duplicatedPhone = allShippers.DataItems.Any(x =>
                    x.ShipperID != data.ShipperID &&
                    string.Equals((x.Phone ?? "").Trim(), data.Phone, StringComparison.OrdinalIgnoreCase));

                if (duplicatedPhone)
                    ModelState.AddModelError(nameof(data.Phone), "Số điện thoại đã tồn tại.");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                if (data.ShipperID == 0)
                    await PartnerDataService.AddShipperAsync(data);
                else
                    await PartnerDataService.UpdateShipperAsync(data);

                TempData["SuccessMessage"] = data.ShipperID == 0
                    ? "Đã bổ sung người giao hàng."
                    : "Đã cập nhật người giao hàng.";

                return RedirectToAction("Index");
            }
            catch
            {
                ModelState.AddModelError("Error", "Hệ thống đang bận, vui lòng thử lại sau !");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                bool deleted = await PartnerDataService.DeleteShipperAsync(id);
                TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                    ? "Đã xóa người giao hàng."
                    : "Không thể xóa người giao hàng.";

                return RedirectToAction("Index");
            }

            var model = await PartnerDataService.GetShipperAsync(id);
            if (model == null)
                return RedirectToAction("Index");

            ViewBag.CanDelete = true;
            return View(model);
        }
    }
}