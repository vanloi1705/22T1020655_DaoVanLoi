using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.HR;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager}")]
    public class EmployeeController : Controller
    {
        private const string EMPLOYEE_SEARCH = "EmployeeSearch";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<PaginationSearchInput>(EMPLOYEE_SEARCH);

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
            var result = await HRDataService.ListEmployeesAsync(input);
            ApplicationContext.SetSessionData(EMPLOYEE_SEARCH, input);
            return View(result);
        }

        public IActionResult Create()
        {
            ViewBag.Title = "Bổ sung nhân viên";
            return View("Edit", new Employee
            {
                EmployeeID = 0,
                IsWorking = true,
                Photo = "nophoto.png"
            });
        }

        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            if (string.IsNullOrWhiteSpace(model.Photo))
                model.Photo = "nophoto.png";

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveData(Employee data, IFormFile? uploadPhoto, bool removePhoto = false)
        {
            try
            {
                ViewBag.Title = data.EmployeeID == 0 ? "Bổ sung nhân viên" : "Cập nhật thông tin nhân viên";

                data.FullName = data.FullName?.Trim() ?? "";
                data.Email = data.Email?.Trim() ?? "";
                data.Phone = data.Phone?.Trim() ?? "";
                data.Address = data.Address?.Trim() ?? "";
                data.Photo = data.Photo?.Trim() ?? "nophoto.png";

                if (string.IsNullOrWhiteSpace(data.FullName))
                    ModelState.AddModelError(nameof(data.FullName), "Vui lòng nhập họ tên nhân viên");

                if (string.IsNullOrWhiteSpace(data.Email))
                    ModelState.AddModelError(nameof(data.Email), "Vui lòng nhập email nhân viên");
                else if (!await HRDataService.ValidateEmployeeEmailAsync(data.Email, data.EmployeeID))
                    ModelState.AddModelError(nameof(data.Email), "Email đã được sử dụng bởi nhân viên khác");

                if (data.BirthDate.HasValue && data.BirthDate.Value.Date > DateTime.Today)
                    ModelState.AddModelError(nameof(data.BirthDate), "Ngày sinh không hợp lệ");

                if (!ModelState.IsValid)
                    return View("Edit", data);

                string employeeFolder = Path.Combine(ApplicationContext.WWWRootPath, "images", "employees");
                if (!Directory.Exists(employeeFolder))
                    Directory.CreateDirectory(employeeFolder);

                string oldPhoto = "nophoto.png";
                if (data.EmployeeID > 0)
                {
                    var oldData = await HRDataService.GetEmployeeAsync(data.EmployeeID);
                    if (oldData != null && !string.IsNullOrWhiteSpace(oldData.Photo))
                        oldPhoto = oldData.Photo;
                }

                if (removePhoto)
                {
                    if (!string.IsNullOrWhiteSpace(oldPhoto) && !string.Equals(oldPhoto, "nophoto.png", StringComparison.OrdinalIgnoreCase))
                    {
                        string oldFilePath = Path.Combine(employeeFolder, oldPhoto);
                        if (System.IO.File.Exists(oldFilePath))
                            System.IO.File.Delete(oldFilePath);
                    }
                    data.Photo = "nophoto.png";
                }

                if (uploadPhoto != null && uploadPhoto.Length > 0)
                {
                    if (!string.IsNullOrWhiteSpace(oldPhoto)
                        && !string.Equals(oldPhoto, "nophoto.png", StringComparison.OrdinalIgnoreCase)
                        && !removePhoto)
                    {
                        string oldFilePath = Path.Combine(employeeFolder, oldPhoto);
                        if (System.IO.File.Exists(oldFilePath))
                            System.IO.File.Delete(oldFilePath);
                    }

                    var fileName = $"{Guid.NewGuid():N}{Path.GetExtension(uploadPhoto.FileName)}";
                    var filePath = Path.Combine(employeeFolder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }

                if (string.IsNullOrWhiteSpace(data.Photo))
                    data.Photo = "nophoto.png";

                if (data.EmployeeID == 0)
                    await HRDataService.AddEmployeeAsync(data);
                else
                    await HRDataService.UpdateEmployeeAsync(data);

                TempData["SuccessMessage"] = data.EmployeeID == 0
                    ? "Đã bổ sung nhân viên."
                    : "Đã cập nhật nhân viên.";

                return RedirectToAction(nameof(Index));
            }
            catch
            {
                ModelState.AddModelError(string.Empty, "Hệ thống đang bận hoặc dữ liệu không hợp lệ. Vui lòng thử lại sau.");
                return View("Edit", data);
            }
        }

        public async Task<IActionResult> Delete(int id)
        {
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            ViewBag.CanDelete = true;
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Employee model)
        {
            bool deleted = await HRDataService.DeleteEmployeeAsync(model.EmployeeID);
            TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
                ? "Đã xóa nhân viên."
                : "Không thể xóa nhân viên.";

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ChangePassword(int id)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(int id, string newPassword, string confirmPassword)
        {
            ViewBag.Title = "Đổi mật khẩu nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu mới.");
            else if (newPassword.Length < 6)
                ModelState.AddModelError("Error", "Mật khẩu mới phải có ít nhất 6 ký tự.");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp.");

            if (!ModelState.IsValid)
                return View(model);

            bool result = await UserAccountService.ResetPasswordAsync(model.Email, newPassword);
            if (!result)
            {
                ModelState.AddModelError("Error", "Không đổi được mật khẩu cho nhân viên này.");
                return View(model);
            }

            TempData["SuccessMessage"] = $"Đã đổi mật khẩu cho nhân viên {model.FullName}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ChangeRole(int id)
        {
            ViewBag.Title = "Thay đổi quyền hạn nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            string currentRoles = await UserAccountService.GetEmployeeRolesAsync(id);
            ViewBag.SelectedRoles = (currentRoles ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().ToLower())
                .ToList();

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeRole(int id, string[] roles)
        {
            ViewBag.Title = "Thay đổi quyền hạn nhân viên";
            var model = await HRDataService.GetEmployeeAsync(id);
            if (model == null)
                return RedirectToAction(nameof(Index));

            roles ??= Array.Empty<string>();
            bool result = await UserAccountService.SaveEmployeeRolesAsync(id, roles);
            if (!result)
            {
                ModelState.AddModelError("Error", "Không lưu được phân quyền.");
                ViewBag.SelectedRoles = roles.ToList();
                return View(model);
            }

            TempData["SuccessMessage"] = $"Đã lưu phân quyền cho nhân viên {model.FullName}.";
            return RedirectToAction(nameof(Index));
        }
    }
}