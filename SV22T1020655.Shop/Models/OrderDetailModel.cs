using SV22T1020655.Models.Sales;
using System.Collections.Generic;

namespace SV22T1020655.Shop.Models
{
    public class OrderDetailModel
    {
        public OrderViewInfo? Order { get; set; }
        public List<OrderDetailViewInfo> Details { get; set; } = new List<OrderDetailViewInfo>();
    }
}