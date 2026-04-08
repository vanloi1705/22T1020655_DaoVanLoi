using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Sales;
using SV22T1020655.Shop.Models;

namespace SV22T1020655.Shop.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        public async Task<IActionResult> History()
        {
            string? customerIdStr = User.FindFirst("UserId")?.Value;
            if (!int.TryParse(customerIdStr, out int customerId))
                return RedirectToAction("Login", "Account");

            var orders = await SalesDataService.ListOrdersByCustomerAsync(customerId);
            return View(orders);
        }

        public async Task<IActionResult> Details(int id)
        {
            string? customerIdStr = User.FindFirst("UserId")?.Value;
            if (!int.TryParse(customerIdStr, out int customerId))
                return RedirectToAction("Login", "Account");

            var order = await SalesDataService.GetCustomerOrderAsync(id, customerId);
            if (order == null) return NotFound();

            return View(new OrderDetailModel
            {
                Order = order,
                Details = await SalesDataService.ListOrderDetailsAsync(id)
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmReceived(int id)
        {
            string? customerIdStr = User.FindFirst("UserId")?.Value;
            if (!int.TryParse(customerIdStr, out int customerId))
                return RedirectToAction("Login", "Account");

            bool result = await SalesDataService.ConfirmReceivedAsync(id, customerId);
            TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                ? $"Bạn đã xác nhận nhận hàng cho đơn #{id}."
                : "Không thể xác nhận nhận hàng cho đơn này.";

            return RedirectToAction("Details", new { id });
        }
    }
}