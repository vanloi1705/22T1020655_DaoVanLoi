using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Catalog;
using SV22T1020655.Models.Partner;
using SV22T1020655.Models.Sales;
using System.Globalization;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = "admin,sales")]
    public class OrderController : Controller
    {
        private const string ORDER_SEARCH = "OrderSearch";
        private const string PRODUCT_SEARCH = "SearchProductToSale";

        public IActionResult Index()
        {
            var input = ApplicationContext.GetSessionData<OrderSearchInput>(ORDER_SEARCH);
            if (input == null)
                input = new OrderSearchInput()
                {
                    Status = 0,
                    DateFrom = null,
                    DateTo = null,
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = ""
                };

            return View(input);
        }

        public async Task<IActionResult> Search(OrderSearchInput input)
        {
            DateTime? ParseDate(string key)
            {
                if (!Request.HasFormContentType || !Request.Form.ContainsKey(key))
                    return null;

                var raw = Request.Form[key].ToString();
                if (string.IsNullOrWhiteSpace(raw))
                    return null;

                string[] formats = { "dd/MM/yyyy", "yyyy-MM-dd" };
                if (DateTime.TryParseExact(raw, formats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                    return date;

                return null;
            }

            var dateFrom = ParseDate("DateFrom");
            var dateTo = ParseDate("DateTo");

            if (dateFrom.HasValue)
                input.DateFrom = dateFrom;

            if (dateTo.HasValue)
                input.DateTo = dateTo;

            var result = await SalesDataService.ListOrdersAsync(input);
            ApplicationContext.SetSessionData(ORDER_SEARCH, input);

            return PartialView(result);
        }

        public IActionResult Create()
        {
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = 3
                };

            return View(input);
        }

        public async Task<IActionResult> SearchProduct(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return View(result);
        }

        public IActionResult ShowCart()
        {
            var cart = ShoppingCartService.GetShoppingCart();
            return View(cart);
        }

        [HttpPost]
        public async Task<IActionResult> AddCartItem(int productID, int quantity, decimal price)
        {
            if (quantity <= 0) return Json(new ApiResult(0, "Số lượng không hợp lệ"));
            if (price <= 0) return Json(new ApiResult(0, "Giá bán không hợp lệ"));

            var product = await CatalogDataService.GetProductAsync(productID);
            if (product == null) return Json(new ApiResult(0, "Mặt hàng không tồn tại"));
            if (!product.IsSelling) return Json(new ApiResult(0, "Mặt hàng này hiện đã ngưng bán"));

            ShoppingCartService.AddCartItem(new OrderDetailViewInfo()
            {
                ProductID = productID,
                Quantity = quantity,
                SalePrice = price,
                ProductName = product.ProductName,
                Unit = product.Unit,
                Photo = product.Photo ?? "nophoto.png"
            });

            return Json(new ApiResult(1));
        }

        public async Task<IActionResult> EditCartItem(int id = 0, int productId = 0)
        {
            OrderDetailViewInfo? item = null;

            if (id > 0)
                item = await SalesDataService.GetDetailAsync(id, productId);
            else
                item = ShoppingCartService.GetCartItem(productId);

            if (item == null)
                return Content("<div class='modal-body text-danger'>Không tìm thấy mặt hàng cần xử lý.</div>", "text/html");

            return PartialView(item);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCartItem(int orderID, int productID, int quantity, decimal salePrice)
        {
            if (quantity <= 0)
                return Json(new ApiResult(0, "Số lượng phải lớn hơn 0"));
            if (salePrice <= 0)
                return Json(new ApiResult(0, "Giá bán phải lớn hơn 0"));

            if (orderID > 0)
            {
                var order = await SalesDataService.GetOrderAsync(orderID);
                if (order == null)
                    return Json(new ApiResult(0, "Đơn hàng không tồn tại"));
                if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                    return Json(new ApiResult(0, "Chỉ được sửa chi tiết khi đơn hàng đang chờ duyệt hoặc đã duyệt"));

                bool updated = await SalesDataService.UpdateDetailAsync(new OrderDetail()
                {
                    OrderID = orderID,
                    ProductID = productID,
                    Quantity = quantity,
                    SalePrice = salePrice
                });

                return Json(updated ? new ApiResult(1) : new ApiResult(0, "Không thể cập nhật mặt hàng trong đơn hàng"));
            }

            ShoppingCartService.UpdateCartItem(productID, quantity, salePrice);
            return Json(new ApiResult(1));
        }

        public async Task<IActionResult> DeleteCartItem(int id = 0, int productId = 0)
        {
            if (Request.Method == "POST")
            {
                if (id > 0)
                {
                    var order = await SalesDataService.GetOrderAsync(id);
                    if (order == null)
                        return Json(new ApiResult(0, "Đơn hàng không tồn tại"));
                    if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)
                        return Json(new ApiResult(0, "Không thể xóa mặt hàng của đơn hàng ở trạng thái hiện tại"));

                    bool deleted = await SalesDataService.DeleteDetailAsync(id, productId);
                    return Json(deleted ? new ApiResult(1) : new ApiResult(0, "Không thể xóa mặt hàng khỏi đơn hàng"));
                }

                ShoppingCartService.RemoveCartItem(productId);
                return Json(new ApiResult(1));
            }

            OrderDetailViewInfo? item = null;
            if (id > 0)
                item = await SalesDataService.GetDetailAsync(id, productId);
            else
                item = ShoppingCartService.GetCartItem(productId);

            if (item == null)
                return Content("<div class='modal-body text-danger'>Không tìm thấy mặt hàng cần xử lý.</div>", "text/html");

            return PartialView(item);
        }

        public IActionResult ClearCart()
        {
            if (Request.Method == "POST")
            {
                ShoppingCartService.ClearCart();
                return Json(new ApiResult(1));
            }

            return PartialView();
        }

        [HttpPost]
        public async Task<IActionResult> CreateOrder(int customerID = 0, string province = "", string address = "")
        {
            if (string.IsNullOrWhiteSpace(province))
                return Json(new ApiResult(0, "Vui lòng chọn tỉnh/thành giao hàng"));
            if (string.IsNullOrWhiteSpace(address))
                return Json(new ApiResult(0, "Vui lòng nhập địa chỉ giao hàng"));

            if (customerID > 0)
            {
                var customer = await PartnerDataService.GetCustomerAsync(customerID);
                if (customer == null)
                    return Json(new ApiResult(0, "Khách hàng không tồn tại"));
            }

            var cart = ShoppingCartService.GetShoppingCart();
            if (cart.Count == 0)
                return Json(new ApiResult(0, "Giỏ hàng đang trống, không lập được đơn hàng"));

            var order = new Order()
            {
                CustomerID = customerID == 0 ? null : customerID,
                DeliveryProvince = province?.Trim(),
                DeliveryAddress = address?.Trim()
            };

            int orderID = await SalesDataService.AddOrderAsync(order);
            if (orderID <= 0)
                return Json(new ApiResult(0, "Không thể lập đơn hàng"));

            foreach (var item in cart)
            {
                item.OrderID = orderID;
                await SalesDataService.AddDetailAsync(item);
            }

            ShoppingCartService.ClearCart();
            TempData["SuccessMessage"] = $"Đã lập đơn hàng #{orderID} thành công.";
            return Json(new ApiResult(orderID));
        }

        public async Task<IActionResult> Detail(int id)
        {
            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
            {
                TempData["ErrorMessage"] = "Đơn hàng không tồn tại.";
                return RedirectToAction(nameof(Index));
            }

            ViewBag.OrderDetails = await SalesDataService.ListDetailsAsync(id);
            ViewBag.CanEditDetails = model.Status == OrderStatusEnum.New || model.Status == OrderStatusEnum.Accepted;
            ViewBag.CanAccept = model.Status == OrderStatusEnum.New;
            ViewBag.CanReject = model.Status == OrderStatusEnum.New;
            ViewBag.CanCancel = model.Status == OrderStatusEnum.New || model.Status == OrderStatusEnum.Accepted;
            ViewBag.CanShip = model.Status == OrderStatusEnum.Accepted;

            // Chỉ được hoàn tất khi đang giao và khách đã bấm xác nhận nhận hàng
            ViewBag.CanFinish = model.Status == OrderStatusEnum.Shipping && model.FinishedTime.HasValue;

            ViewBag.CanDelete = model.Status == OrderStatusEnum.New || model.Status == OrderStatusEnum.Cancelled || model.Status == OrderStatusEnum.Rejected;

            return View(model);
        }

        public async Task<IActionResult> Accept(int id)
        {
            if (Request.Method == "POST")
            {
                int employeeID = GetCurrentEmployeeId();
                if (employeeID <= 0)
                {
                    TempData["ErrorMessage"] = "Không xác định được nhân viên đăng nhập.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                bool result = await SalesDataService.AcceptOrderAsync(id, employeeID);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đã duyệt đơn hàng #{id}."
                    : "Không thể duyệt đơn hàng ở trạng thái hiện tại.";

                return RedirectToAction(nameof(Detail), new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            return PartialView(order);
        }

        public async Task<IActionResult> Shipping(int id, int shipperID = 0)
        {
            if (Request.Method == "POST")
            {
                if (shipperID <= 0)
                {
                    TempData["ErrorMessage"] = "Vui lòng chọn người giao hàng.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                bool result = await SalesDataService.ShipOrderAsync(id, shipperID);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đơn hàng #{id} đã được chuyển giao cho người giao hàng."
                    : "Không thể chuyển giao hàng cho đơn hàng ở trạng thái hiện tại.";

                return RedirectToAction(nameof(Detail), new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            ViewBag.Shippers = await SelectListHelper.ShippersAsync();
            return PartialView(order);
        }

        public async Task<IActionResult> Finish(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.CompleteOrderAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đơn hàng #{id} đã được hoàn tất."
                    : "Chỉ được hoàn tất sau khi khách hàng xác nhận đã nhận hàng.";

                return RedirectToAction(nameof(Detail), new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            if (order.Status != OrderStatusEnum.Shipping || !order.FinishedTime.HasValue)
                return Content("<div class='modal-body text-danger'>Khách hàng chưa xác nhận đã nhận hàng, chưa thể hoàn tất đơn này.</div>", "text/html");

            return PartialView(order);
        }

        public async Task<IActionResult> Reject(int id)
        {
            if (Request.Method == "POST")
            {
                int employeeID = GetCurrentEmployeeId();
                if (employeeID <= 0)
                {
                    TempData["ErrorMessage"] = "Không xác định được nhân viên đăng nhập.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                bool result = await SalesDataService.RejectOrderAsync(id, employeeID);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đã từ chối đơn hàng #{id}."
                    : "Không thể từ chối đơn hàng ở trạng thái hiện tại.";

                return RedirectToAction(nameof(Detail), new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            return PartialView(order);
        }

        public async Task<IActionResult> Cancel(int id)
        {
            if (Request.Method == "POST")
            {
                bool result = await SalesDataService.CancelOrderAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đã hủy đơn hàng #{id}."
                    : "Không thể hủy đơn hàng ở trạng thái hiện tại.";

                return RedirectToAction(nameof(Detail), new { id });
            }

            var order = await SalesDataService.GetOrderAsync(id);
            if (order == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            return PartialView(order);
        }

        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                var order = await SalesDataService.GetOrderAsync(id);
                if (order == null)
                {
                    TempData["ErrorMessage"] = "Đơn hàng không tồn tại.";
                    return RedirectToAction(nameof(Index));
                }

                if (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Cancelled && order.Status != OrderStatusEnum.Rejected)
                {
                    TempData["ErrorMessage"] = "Chỉ được xóa đơn hàng mới, đã hủy hoặc bị từ chối.";
                    return RedirectToAction(nameof(Detail), new { id });
                }

                bool result = await SalesDataService.DeleteOrderAsync(id);
                TempData[result ? "SuccessMessage" : "ErrorMessage"] = result
                    ? $"Đã xóa đơn hàng #{id}."
                    : "Không thể xóa đơn hàng.";

                return RedirectToAction(nameof(Index));
            }

            var model = await SalesDataService.GetOrderAsync(id);
            if (model == null)
                return Content("<div class='modal-body text-danger'>Đơn hàng không tồn tại.</div>", "text/html");

            return PartialView(model);
        }

        private int GetCurrentEmployeeId()
        {
            var userData = User.GetUserData();
            if (userData == null)
                return 0;

            return int.TryParse(userData.UserId, out int employeeID) ? employeeID : 0;
        }
    }
}