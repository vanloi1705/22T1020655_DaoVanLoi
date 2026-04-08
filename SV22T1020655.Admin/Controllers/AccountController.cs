using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.Admin.Models;
using SV22T1020655.BusinessLayers;

namespace SV22T1020655.Admin.Controllers
{
    [AllowAnonymous]
    public class AccountController : Controller
    {
        public IActionResult Login(string? returnUrl = null)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToAction("Index", "Home");

            ViewBag.ReturnUrl = returnUrl ?? "";
            return View(new LoginViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl ?? "";

            if (!ModelState.IsValid)
                return View(model);

            var userAccount = await UserAccountService.AuthenticateAsync(model.UserName, model.Password);
            if (userAccount == null)
            {
                ModelState.AddModelError("Error", "Tên đăng nhập hoặc mật khẩu không đúng.");
                return View(model);
            }

            var roles = (userAccount.RoleNames ?? "")
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(x => x.Trim().ToLower())
                .Distinct()
                .ToList();

            bool isAdminUser = roles.Contains(WebUserRoles.Administrator)
                               || roles.Contains(WebUserRoles.DataManager)
                               || roles.Contains(WebUserRoles.Sales);

            if (!isAdminUser)
            {
                ModelState.AddModelError("Error", "Tài khoản của bạn không có quyền truy cập.");
                return View(model);
            }

            var webUserData = new WebUserData
            {
                UserId = userAccount.UserId ?? "",
                UserName = userAccount.UserName ?? "",
                DisplayName = userAccount.DisplayName ?? "",
                Email = userAccount.Email ?? "",
                Photo = string.IsNullOrWhiteSpace(userAccount.Photo) ? "nophoto.png" : userAccount.Photo,
                Roles = roles
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                webUserData.CreatePrincipal(),
                new AuthenticationProperties
                {
                    IsPersistent = model.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddDays(model.RememberMe ? 7 : 1)
                });

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            return RedirectToAction("Index", "Home");
        }

        [Authorize]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction(nameof(Login));
        }

        [Authorize]
        public IActionResult AccessDenied()
        {
            return View();
        }

        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [Authorize]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(string oldPassword, string newPassword, string confirmPassword)
        {
            if (string.IsNullOrWhiteSpace(oldPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu cũ.");

            if (string.IsNullOrWhiteSpace(newPassword))
                ModelState.AddModelError("Error", "Vui lòng nhập mật khẩu mới.");
            else if (newPassword.Length < 6)
                ModelState.AddModelError("Error", "Mật khẩu mới phải có ít nhất 6 ký tự.");

            if (newPassword != confirmPassword)
                ModelState.AddModelError("Error", "Xác nhận mật khẩu không khớp.");

            if (!ModelState.IsValid)
                return View();

            var userData = User.GetUserData();
            string userName = userData?.UserName ?? "";

            if (string.IsNullOrWhiteSpace(userName))
            {
                ModelState.AddModelError("Error", "Không xác định được tài khoản đăng nhập.");
                return View();
            }

            bool result = await UserAccountService.ChangePasswordAsync(userName, oldPassword, newPassword);
            if (!result)
            {
                ModelState.AddModelError("Error", "Mật khẩu cũ không đúng hoặc không thể đổi mật khẩu.");
                return View();
            }

            TempData["SuccessMessage"] = "Đổi mật khẩu thành công.";
            return RedirectToAction("Index", "Home");
        }
    }
}