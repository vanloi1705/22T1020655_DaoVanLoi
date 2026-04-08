using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Partner;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class CustomerController : Controller
    {
        private const string CUSTOMER_SEARCH = "CustomerSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(CUSTOMER_SEARCH)
                        ?? new PaginationSearchInput { Page = 1, PageSize = ApplicationContext.PageSize, SearchValue = "" };
            return View(input);
        }

        public async Task<IActionResult> Search(PaginationSearchInput input)
        {
            var result = await PartnerDataService.ListCustomersAsync(input);
            ApplicationContext.SetSessionData(CUSTOMER_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung Khách hàng";
            return View("Edit", new Customer { CustomerID = 0 });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin Khách hàng";
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Customer data)
        {
            ViewBag.Title = data.CustomerID == 0 ? "Bổ sung Khách hàng" : "Cập nhật thông tin Khách hàng";

            data.CustomerName = data.CustomerName?.Trim() ?? "";
            data.ContactName = string.IsNullOrWhiteSpace(data.ContactName) ? data.CustomerName : data.ContactName.Trim();
            data.Email = data.Email?.Trim() ?? "";
            data.Phone = data.Phone?.Trim() ?? "";
            data.Address = data.Address?.Trim() ?? "";
            data.Province = data.Province?.Trim() ?? "";

            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError(nameof(data.CustomerName), "Vui lòng nhập tên khách hàng");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError(nameof(data.Email), "Email không được để trống");
            else if (!await PartnerDataService.ValidatelCustomerEmailAsync(data.Email, data.CustomerID))
                ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng");
            if (string.IsNullOrWhiteSpace(data.Province))
                ModelState.AddModelError(nameof(data.Province), "Vui lòng chọn tỉnh/thành");

            var allCustomers = await PartnerDataService.ListCustomersAsync(new PaginationSearchInput
            {
                Page = 1,
                PageSize = 10000,
                SearchValue = ""
            });

            if (!string.IsNullOrWhiteSpace(data.Phone) && allCustomers.DataItems.Any(x => x.CustomerID != data.CustomerID
                && string.Equals((x.Phone ?? "").Trim(), data.Phone, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(data.Phone), "Số điện thoại đã được sử dụng bởi khách hàng khác.");
            }

            if (!ModelState.IsValid)
                return View("Edit", data);

            try
            {
                if (data.CustomerID == 0)
                    await PartnerDataService.AddCustomerAsync(data);
                else
                    await PartnerDataService.UpdateCustomerAsync(data);

                TempData["SuccessMessage"] = data.CustomerID == 0 ? "Đã bổ sung khách hàng." : "Đã cập nhật khách hàng.";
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
                await PartnerDataService.DeleteCustomerAsync(id);
                return RedirectToAction(nameof(Index));
            }

            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            ViewBag.CanDelete = !await PartnerDataService.IsUsedCustomerAsync(id);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            var model = await PartnerDataService.GetCustomerAsync(id);
            if (model == null) return RedirectToAction(nameof(Index));

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu mới.");
            else if (newPassword.Length < 6)
                ModelState.AddModelError("Error", "Mật khẩu mới phải có ít nhất 6 ký tự.");
            else if (newPassword != confirmPassword)
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp.");

            if (!ModelState.IsValid)
                return View(model);

            bool result = await UserAccountService.ResetPasswordAsync(model.Email, newPassword);
            if (!result)
            {
                ModelState.AddModelError("Error", "Không thể đổi mật khẩu cho khách hàng này.");
                return View(model);
            }

            TempData["SuccessMessage"] = $"Đã đổi mật khẩu cho khách hàng {model.CustomerName}.";
            return RedirectToAction(nameof(Index));
        }
    }
}