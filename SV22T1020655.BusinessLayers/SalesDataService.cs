using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.DataLayers.SQLServer;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Sales;

namespace SV22T1020655.BusinessLayers
{
    public static class SalesDataService
    {
        private static readonly IOrderRepository orderDB;

        static SalesDataService()
        {
            orderDB = new OrderRepository(Configuration.ConnectionString);
        }

        #region Order

        public static async Task<Order?> InitOrderAsync(int customerID, string deliveryProvince, string deliveryAddress, List<OrderDetail> details)
        {
            var order = new Order()
            {
                CustomerID = customerID,
                OrderTime = DateTime.Now,
                DeliveryProvince = deliveryProvince,
                DeliveryAddress = deliveryAddress,
                Status = OrderStatusEnum.New
            };

            int orderID = await orderDB.AddAsync(order);
            if (orderID > 0)
            {
                foreach (var item in details)
                {
                    item.OrderID = orderID;
                    await orderDB.AddDetailAsync(item);
                }
                order.OrderID = orderID;
                return order;
            }
            return null;
        }

        public static string GetCustomerStatusText(OrderViewInfo order)
        {
            if (order.Status == OrderStatusEnum.New)
                return "Chờ xác nhận";

            if (order.Status == OrderStatusEnum.Accepted)
                return "Đã xác nhận, đang chuẩn bị giao";

            if (order.Status == OrderStatusEnum.Shipping)
            {
                if (order.FinishedTime.HasValue)
                    return "Bạn đã xác nhận nhận hàng, chờ shop hoàn tất";
                return "Đang giao hàng";
            }

            if (order.Status == OrderStatusEnum.Completed)
                return "Đã giao thành công";

            if (order.Status == OrderStatusEnum.Cancelled)
                return "Đã hủy";

            if (order.Status == OrderStatusEnum.Rejected)
                return "Bị từ chối";

            return "Không xác định";
        }

        public static string GetAdminStatusText(OrderViewInfo order)
        {
            if (order.Status == OrderStatusEnum.New)
                return "Đơn hàng mới";

            if (order.Status == OrderStatusEnum.Accepted)
                return "Đã duyệt";

            if (order.Status == OrderStatusEnum.Shipping)
            {
                if (order.FinishedTime.HasValue)
                    return "Khách đã nhận hàng, chờ hoàn tất";
                return "Đang giao hàng";
            }

            if (order.Status == OrderStatusEnum.Completed)
                return "Đã hoàn tất";

            if (order.Status == OrderStatusEnum.Cancelled)
                return "Đã hủy";

            if (order.Status == OrderStatusEnum.Rejected)
                return "Bị từ chối";

            return "Không xác định";
        }

        public static async Task<List<OrderViewInfo>> ListOrdersByCustomerAsync(int customerID)
        {
            var input = new OrderSearchInput { CustomerID = customerID, Page = 1, PageSize = 100 };
            var result = await orderDB.ListAsync(input);
            var list = result?.DataItems ?? new List<OrderViewInfo>();

            foreach (var item in list)
            {
                item.StatusDescription = GetCustomerStatusText(item);
            }
            return list;
        }

        public static async Task<List<OrderDetailViewInfo>> ListOrderDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        public static async Task<PagedResult<OrderViewInfo>> ListOrdersAsync(OrderSearchInput input)
        {
            var result = await orderDB.ListAsync(input);
            foreach (var item in result.DataItems)
            {
                item.StatusDescription = GetAdminStatusText(item);
            }
            return result;
        }

        public static async Task<OrderViewInfo?> GetOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order != null)
            {
                order.StatusDescription = GetAdminStatusText(order);
            }
            return order;
        }

        public static async Task<OrderViewInfo?> GetCustomerOrderAsync(int orderID, int customerID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.CustomerID != customerID)
                return null;

            order.StatusDescription = GetCustomerStatusText(order);
            return order;
        }

        public static async Task<int> AddOrderAsync(Order data)
        {
            data.Status = OrderStatusEnum.New;
            data.OrderTime = DateTime.Now;
            return await orderDB.AddAsync(data);
        }

        public static async Task<bool> UpdateOrderAsync(Order data)
        {
            return await orderDB.UpdateAsync(data);
        }

        public static async Task<bool> DeleteOrderAsync(int orderID)
        {
            return await orderDB.DeleteAsync(orderID);
        }

        #endregion

        #region Order Status Processing

        public static async Task<bool> AcceptOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;
            order.EmployeeID = employeeID;
            order.AcceptTime = DateTime.Now;
            order.Status = OrderStatusEnum.Accepted;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> RejectOrderAsync(int orderID, int employeeID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.New) return false;
            order.EmployeeID = employeeID;
            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Rejected;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> CancelOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || (order.Status != OrderStatusEnum.New && order.Status != OrderStatusEnum.Accepted)) return false;
            order.FinishedTime = DateTime.Now;
            order.Status = OrderStatusEnum.Cancelled;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> ShipOrderAsync(int orderID, int shipperID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Accepted) return false;
            order.ShipperID = shipperID;
            order.ShippedTime = DateTime.Now;
            order.FinishedTime = null;
            order.Status = OrderStatusEnum.Shipping;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> CompleteOrderAsync(int orderID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.Status != OrderStatusEnum.Shipping || !order.FinishedTime.HasValue)
                return false;

            order.Status = OrderStatusEnum.Completed;
            return await orderDB.UpdateAsync(order);
        }

        public static async Task<bool> ConfirmReceivedAsync(int orderID, int customerID)
        {
            var order = await orderDB.GetAsync(orderID);
            if (order == null || order.CustomerID != customerID || order.Status != OrderStatusEnum.Shipping || order.FinishedTime.HasValue)
                return false;

            order.FinishedTime = DateTime.Now;
            return await orderDB.UpdateAsync(order);
        }

        #endregion

        #region Order Detail

        public static async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            return await orderDB.ListDetailsAsync(orderID);
        }

        public static async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            return await orderDB.GetDetailAsync(orderID, productID);
        }

        public static async Task<bool> AddDetailAsync(OrderDetail data)
        {
            return await orderDB.AddDetailAsync(data);
        }

        public static async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            return await orderDB.UpdateDetailAsync(data);
        }

        public static async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            return await orderDB.DeleteDetailAsync(orderID, productID);
        }

        #endregion
    }
}