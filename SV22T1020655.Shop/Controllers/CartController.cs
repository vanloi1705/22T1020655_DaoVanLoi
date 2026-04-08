using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.DataDictionary;
using SV22T1020655.Models.Sales;
using SV22T1020655.Shop.Models;
using System.Text.Json;

namespace SV22T1020655.Shop.Controllers
{
    public class CartController : Controller
    {
        private string GetCartSessionKey()
        {
            var userId = User.FindFirst("UserId")?.Value;
            return string.IsNullOrWhiteSpace(userId) ? "Guest_Cart" : $"Cart_{userId}";
        }

        private List<CartItem> GetCart()
        {
            var sessionData = HttpContext.Session.GetString(GetCartSessionKey());
            if (string.IsNullOrEmpty(sessionData)) return new List<CartItem>();
            return JsonSerializer.Deserialize<List<CartItem>>(sessionData) ?? new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString(GetCartSessionKey(), JsonSerializer.Serialize(cart));
        }

        public IActionResult Index() => View(GetCart());

        [HttpGet]
        public async Task<IActionResult> AddToCart(int productID, int quantity = 1)
        {
            return await AddItem(productID, quantity, false);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCartPost(int productID, int quantity = 1)
        {
            return await AddItem(productID, quantity, true);
        }

        [HttpPost]
        public async Task<IActionResult> AddToCartAjax(int productID, int quantity = 1)
        {
            quantity = quantity <= 0 ? 1 : quantity;
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productID);
            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product == null)
                    return Json(new { success = false, message = "Sản phẩm không tồn tại." });

                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo ?? "",
                    Unit = product.Unit,
                    Price = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveCart(cart);
            return Json(new
            {
                success = true,
                message = "Đã thêm sản phẩm vào giỏ hàng.",
                cartCount = cart.Sum(m => m.Quantity)
            });
        }

        private async Task<IActionResult> AddItem(int productID, int quantity, bool redirectBackToDetails)
        {
            quantity = quantity <= 0 ? 1 : quantity;
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == productID);
            if (item == null)
            {
                var product = await CatalogDataService.GetProductAsync(productID);
                if (product == null) return RedirectToAction("Index", "Product");

                cart.Add(new CartItem
                {
                    ProductID = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo ?? "",
                    Unit = product.Unit,
                    Price = product.Price,
                    Quantity = quantity
                });
            }
            else
            {
                item.Quantity += quantity;
            }

            SaveCart(cart);
            TempData["SuccessMessage"] = "Đã thêm sản phẩm vào giỏ hàng.";
            if (redirectBackToDetails)
                return RedirectToAction("Details", "Product", new { id = productID });
            return RedirectToAction("Index");
        }

        [HttpPost]
        public IActionResult UpdateQuantity(int productID, int quantity)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(x => x.ProductID == productID);
            if (item != null)
            {
                if (quantity <= 0)
                    cart.Remove(item);
                else
                    item.Quantity = quantity;
                SaveCart(cart);
            }
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            var item = cart.FirstOrDefault(m => m.ProductID == id);
            if (item != null) cart.Remove(item);
            SaveCart(cart);
            return RedirectToAction("Index");
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Clear()
        {
            HttpContext.Session.Remove(GetCartSessionKey());
            return RedirectToAction("Index");
        }

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> Checkout()
        {
            var cart = GetCart();
            if (cart.Count == 0) return RedirectToAction("Index");

            var currentCustomer = await GetCurrentCustomer();
            var model = new CheckoutViewModel
            {
                CartItems = cart,
                Customer = currentCustomer,
                ReceiverName = currentCustomer?.CustomerName ?? "",
                Phone = currentCustomer?.Phone ?? "",
                DeliveryProvince = currentCustomer?.Province ?? "",
                DeliveryAddress = currentCustomer?.Address ?? "",
                Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>()
            };
            return View(model);
        }

        [Authorize]
        [HttpPost]
        public async Task<IActionResult> InitOrder(CheckoutViewModel model)
        {
            var cart = GetCart();
            if (cart.Count == 0) return RedirectToAction("Index");

            if (string.IsNullOrWhiteSpace(model.DeliveryProvince) || string.IsNullOrWhiteSpace(model.DeliveryAddress))
            {
                ModelState.AddModelError("", "Vui lòng nhập đầy đủ thông tin giao hàng.");
            }

            string? customerIdStr = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrWhiteSpace(customerIdStr) || !int.TryParse(customerIdStr, out int customerId))
                return RedirectToAction("Login", "Account");

            if (!ModelState.IsValid)
            {
                model.CartItems = cart;
                model.Customer = await GetCurrentCustomer();
                model.Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>();
                return View("Checkout", model);
            }

            var details = cart.Select(m => new OrderDetail
            {
                ProductID = m.ProductID,
                Quantity = m.Quantity,
                SalePrice = m.Price
            }).ToList();

            var result = await SalesDataService.InitOrderAsync(customerId, model.DeliveryProvince, model.DeliveryAddress, details);
            if (result != null && result.OrderID > 0)
            {
                HttpContext.Session.Remove(GetCartSessionKey());
                TempData["LatestOrderId"] = result.OrderID;
                return RedirectToAction("Finish");
            }

            ModelState.AddModelError("", "Không thể tạo đơn hàng. Vui lòng thử lại sau.");
            model.CartItems = cart;
            model.Customer = await GetCurrentCustomer();
            model.Provinces = DictionaryDataService.ListProvinces() ?? new List<Province>();
            return View("Checkout", model);
        }

        [Authorize]
        public IActionResult Finish() => View();

        public IActionResult GetCartCount()
        {
            return Json(GetCart().Sum(m => m.Quantity));
        }

        private async Task<SV22T1020655.Models.Partner.Customer?> GetCurrentCustomer()
        {
            string? userIdStr = User.FindFirst("UserId")?.Value;
            if (int.TryParse(userIdStr, out int userId))
                return await CustomerDataService.GetCustomerAsync(userId);
            return null;
        }
    }
}