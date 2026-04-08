using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.DataDictionary;
using SV22T1020655.Models.Partner;
using SV22T1020655.Shop.Models;
using System.Security.Claims;
using System.Text.RegularExpressions;

namespace SV22T1020655.Shop.Controllers
{
    [Authorize]
    public class AccountController : Controller
    {
        [AllowAnonymous]
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true) return RedirectToAction("Index", "Home");
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl = null)
        {
            var account = await UserAccountService.AuthenticateAsync(username ?? "", password ?? "");
            if (account == null)
            {
                ModelState.AddModelError("", "Tên đăng nhập hoặc mật khẩu không chính xác.");
                ViewBag.ReturnUrl = returnUrl;
                return View();
            }

            var claims = new List<Claim>
            {
                new Claim("UserId", account.UserId),
                new Claim(ClaimTypes.Name, account.UserName),
                new Claim("DisplayName", account.DisplayName ?? account.UserName),
                new Claim("Photo", account.Photo ?? ""),
                new Claim(ClaimTypes.Role, "Customer")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);
            return RedirectToAction("Index", "Home");
        }

        [AllowAnonymous]
        [HttpGet]
        public IActionResult Register()
        {
            ViewBag.Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>();
            return View(new Customer());
        }

        [AllowAnonymous]
        [HttpPost]
        public async Task<IActionResult> Register(Customer data, string Password, string ConfirmPassword)
        {
            if (string.IsNullOrWhiteSpace(data.CustomerName))
                ModelState.AddModelError("CustomerName", "Vui lòng nhập họ tên.");
            if (string.IsNullOrWhiteSpace(data.Email))
                ModelState.AddModelError("Email", "Vui lòng nhập email.");
            if (string.IsNullOrWhiteSpace(Password))
                ModelState.AddModelError("Password", "Vui lòng nhập mật khẩu.");
            else if (!Regex.IsMatch(Password, @"^\d{6,}$"))
                ModelState.AddModelError("Password", "Mật khẩu phải có ít nhất 6 chữ số và chỉ gồm số.");
            if (Password != ConfirmPassword)
                ModelState.AddModelError("ConfirmPassword", "Mật khẩu xác nhận không khớp.");

            if (ModelState.IsValid)
            {
                data.Password = Password;
                data.ContactName = data.CustomerName;
                int customerId = await CustomerDataService.RegisterAsync(data);

                if (customerId > 0)
                {
                    TempData["SuccessMessage"] = "Đăng ký tài khoản thành công. Bạn có thể đăng nhập ngay.";
                    return RedirectToAction("Login");
                }
                if (customerId == -1)
                    ModelState.AddModelError("Email", "Email này đã được đăng ký bởi tài khoản khác.");
                else
                    ModelState.AddModelError("", "Đăng ký không thành công. Vui lòng thử lại sau.");
            }

            ViewBag.Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>();
            data.ContactName = data.CustomerName;
            return View(data);
        }

        [AllowAnonymous]
        public IActionResult AccessDenied()
        {
            return View();
        }

        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            var customer = await GetCurrentCustomer();
            if (customer == null) return RedirectToAction("Login");

            return View(new ProfileViewModel
            {
                Customer = customer,
                Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>()
            });
        }

        [HttpPost]
        public async Task<IActionResult> UpdateProfile(Customer data)
        {
            var currentCustomer = await GetCurrentCustomer();
            if (currentCustomer == null) return RedirectToAction("Login");

            currentCustomer.CustomerName = data.CustomerName;
            currentCustomer.ContactName = string.IsNullOrWhiteSpace(data.ContactName) ? data.CustomerName : data.ContactName;
            currentCustomer.Phone = data.Phone;
            currentCustomer.Address = data.Address;
            currentCustomer.Province = data.Province;

            bool result = await CustomerDataService.UpdateCustomerAsync(currentCustomer);
            if (result)
            {
                TempData["Message"] = "Cập nhật thông tin thành công.";
                return RedirectToAction("Profile");
            }

            ModelState.AddModelError("", "Cập nhật thông tin thất bại.");
            return View("Profile", new ProfileViewModel
            {
                Customer = currentCustomer,
                Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>()
            });
        }

        [HttpPost]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword) || string.IsNullOrWhiteSpace(newPassword))
                return Json(new { success = false, message = "Vui lòng nhập đầy đủ thông tin mật khẩu." });
            if (!Regex.IsMatch(newPassword, @"^\d{6,}$"))
                return Json(new { success = false, message = "Mật khẩu mới phải có ít nhất 6 chữ số và chỉ gồm số." });
            if (newPassword != confirmPassword)
                return Json(new { success = false, message = "Xác nhận mật khẩu mới không khớp." });

            bool result = await UserAccountService.ChangePasswordAsync(User.Identity?.Name ?? "", oldPassword, newPassword);
            return Json(new
            {
                success = result,
                message = result ? "Đổi mật khẩu thành công." : "Mật khẩu cũ không chính xác."
            });
        }

        private async Task<Customer?> GetCurrentCustomer()
        {
            string? userIdStr = User.FindFirst("UserId")?.Value;
            if (int.TryParse(userIdStr, out int userId))
                return await CustomerDataService.GetCustomerAsync(userId);
            return null;
        }
    }
}