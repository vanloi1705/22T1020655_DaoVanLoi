using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020655.Admin.Models;
using SV22T1020655.BusinessLayers;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Sales;

namespace SV22T1020655.Admin.Controllers
{
    [Authorize(Roles = $"{WebUserRoles.Administrator},{WebUserRoles.DataManager},{WebUserRoles.Sales}")]
    public class HomeController : Controller
    {
        public async Task<IActionResult> Index()
        {
            var model = new DashboardViewModel();

            using (var connection = new SqlConnection(Configuration.ConnectionString))
            {
                await connection.OpenAsync();

                model.TodayRevenue = await GetTodayRevenueAsync(connection);
                model.TotalOrders = await ExecuteScalarIntAsync(connection, "SELECT COUNT(*) FROM Orders");
                model.PendingOrders = await ExecuteScalarIntAsync(connection,
                    @"SELECT COUNT(*) FROM Orders WHERE Status IN (@newStatus, @acceptedStatus, @shippingStatus)",
                    new[]
                    {
                        new SqlParameter("@newStatus", (int)OrderStatusEnum.New),
                        new SqlParameter("@acceptedStatus", (int)OrderStatusEnum.Accepted),
                        new SqlParameter("@shippingStatus", (int)OrderStatusEnum.Shipping)
                    });
                model.TotalCustomers = await ExecuteScalarIntAsync(connection, "SELECT COUNT(*) FROM Customers");
                model.TotalProducts = await ExecuteScalarIntAsync(connection, "SELECT COUNT(*) FROM Products");
                model.MonthlyRevenue = await GetMonthlyRevenueAsync(connection);
                model.TopProducts = await GetTopProductsAsync(connection);
            }

            var recentResult = await SalesDataService.ListOrdersAsync(new OrderSearchInput
            {
                Page = 1,
                PageSize = 5,
                SearchValue = "",
                Status = 0,
                DateFrom = null,
                DateTo = null
            });

            model.RecentOrders = (recentResult?.DataItems ?? new List<OrderViewInfo>())
                .Where(x => x.Status == OrderStatusEnum.New
                         || x.Status == OrderStatusEnum.Accepted
                         || x.Status == OrderStatusEnum.Shipping)
                .OrderByDescending(x => x.OrderTime)
                .Take(5)
                .ToList();

            foreach (var item in model.RecentOrders)
                item.StatusDescription = GetStatusDescription(item.Status);

            return View(model);
        }

        private static async Task<int> ExecuteScalarIntAsync(SqlConnection connection, string sql, params SqlParameter[] parameters)
        {
            using var command = new SqlCommand(sql, connection);
            if (parameters.Length > 0)
                command.Parameters.AddRange(parameters);

            var result = await command.ExecuteScalarAsync();
            return result == null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
        }

        private static async Task<decimal> GetTodayRevenueAsync(SqlConnection connection)
        {
            const string sql = @"
                SELECT ISNULL(SUM(od.Quantity * od.SalePrice), 0)
                FROM Orders o
                INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
                WHERE CAST(o.OrderTime AS date) = CAST(GETDATE() AS date)
                  AND o.Status IN (@newStatus, @acceptedStatus, @shippingStatus, @completedStatus)";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@newStatus", (int)OrderStatusEnum.New);
            command.Parameters.AddWithValue("@acceptedStatus", (int)OrderStatusEnum.Accepted);
            command.Parameters.AddWithValue("@shippingStatus", (int)OrderStatusEnum.Shipping);
            command.Parameters.AddWithValue("@completedStatus", (int)OrderStatusEnum.Completed);

            var result = await command.ExecuteScalarAsync();
            return result == null || result == DBNull.Value ? 0 : Convert.ToDecimal(result);
        }

        private static async Task<List<DashboardRevenuePoint>> GetMonthlyRevenueAsync(SqlConnection connection)
        {
            var result = new List<DashboardRevenuePoint>();
            var startMonth = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1).AddMonths(-5);

            const string sql = @"
                SELECT YEAR(o.OrderTime) AS [Year], MONTH(o.OrderTime) AS [Month],
                       ISNULL(SUM(od.Quantity * od.SalePrice), 0) AS Revenue
                FROM Orders o
                INNER JOIN OrderDetails od ON o.OrderID = od.OrderID
                WHERE o.OrderTime >= @startDate
                  AND o.Status IN (@newStatus, @acceptedStatus, @shippingStatus, @completedStatus)
                GROUP BY YEAR(o.OrderTime), MONTH(o.OrderTime)";

            var revenueMap = new Dictionary<string, decimal>();
            using (var command = new SqlCommand(sql, connection))
            {
                command.Parameters.AddWithValue("@startDate", startMonth);
                command.Parameters.AddWithValue("@newStatus", (int)OrderStatusEnum.New);
                command.Parameters.AddWithValue("@acceptedStatus", (int)OrderStatusEnum.Accepted);
                command.Parameters.AddWithValue("@shippingStatus", (int)OrderStatusEnum.Shipping);
                command.Parameters.AddWithValue("@completedStatus", (int)OrderStatusEnum.Completed);

                using var reader = await command.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    var year = Convert.ToInt32(reader["Year"]);
                    var month = Convert.ToInt32(reader["Month"]);
                    var revenue = Convert.ToDecimal(reader["Revenue"]);
                    revenueMap[$"{year}-{month}"] = revenue;
                }
            }

            for (var i = 0; i < 6; i++)
            {
                var current = startMonth.AddMonths(i);
                revenueMap.TryGetValue($"{current.Year}-{current.Month}", out var revenue);
                result.Add(new DashboardRevenuePoint
                {
                    MonthText = $"Tháng {current.Month}",
                    Revenue = revenue
                });
            }

            return result;
        }

        private static async Task<List<DashboardTopProductItem>> GetTopProductsAsync(SqlConnection connection)
        {
            var result = new List<DashboardTopProductItem>();
            const string sql = @"
                SELECT TOP 4 p.ProductName, SUM(od.Quantity) AS TotalQuantity
                FROM OrderDetails od
                INNER JOIN Products p ON od.ProductID = p.ProductID
                INNER JOIN Orders o ON od.OrderID = o.OrderID
                WHERE o.Status IN (@newStatus, @acceptedStatus, @shippingStatus, @completedStatus)
                GROUP BY p.ProductName
                ORDER BY SUM(od.Quantity) DESC, p.ProductName";

            using var command = new SqlCommand(sql, connection);
            command.Parameters.AddWithValue("@newStatus", (int)OrderStatusEnum.New);
            command.Parameters.AddWithValue("@acceptedStatus", (int)OrderStatusEnum.Accepted);
            command.Parameters.AddWithValue("@shippingStatus", (int)OrderStatusEnum.Shipping);
            command.Parameters.AddWithValue("@completedStatus", (int)OrderStatusEnum.Completed);

            using var reader = await command.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                result.Add(new DashboardTopProductItem
                {
                    ProductName = Convert.ToString(reader["ProductName"]) ?? "",
                    Quantity = Convert.ToInt32(reader["TotalQuantity"])
                });
            }

            return result;
        }

        private static string GetStatusDescription(OrderStatusEnum status)
        {
            return status switch
            {
                OrderStatusEnum.New => "Đang chờ duyệt",
                OrderStatusEnum.Accepted => "Đã duyệt",
                OrderStatusEnum.Shipping => "Chờ giao hàng",
                OrderStatusEnum.Completed => "Hoàn tất",
                OrderStatusEnum.Cancelled => "Đã hủy",
                OrderStatusEnum.Rejected => "Bị từ chối",
                _ => "Không xác định"
            };
        }
    }
}