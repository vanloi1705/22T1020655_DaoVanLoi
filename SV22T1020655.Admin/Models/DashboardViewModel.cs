using SV22T1020655.Models.Sales;

namespace SV22T1020655.Admin.Models
{
    public class DashboardViewModel
    {
        public decimal TodayRevenue { get; set; }
        public int TotalOrders { get; set; }
        public int PendingOrders { get; set; }
        public int TotalCustomers { get; set; }
        public int TotalProducts { get; set; }
        public List<OrderViewInfo> RecentOrders { get; set; } = new();
        public List<DashboardRevenuePoint> MonthlyRevenue { get; set; } = new();
        public List<DashboardTopProductItem> TopProducts { get; set; } = new();
    }

    public class DashboardRevenuePoint
    {
        public string MonthText { get; set; } = "";
        public decimal Revenue { get; set; }
    }

    public class DashboardTopProductItem
    {
        public string ProductName { get; set; } = "";
        public int Quantity { get; set; }
    }
}