namespace SV22T1020655.Shop.Models
{
    public class CartItem
    {
        public int ProductID { get; set; }
        public string ProductName { get; set; } = "";
        public string Photo { get; set; } = "";
        public string Unit { get; set; } = "";
        public int Quantity { get; set; }
        // Đổi SalePrice thành Price để hết lỗi CS0117 và CS1061
        public decimal Price { get; set; }
        public decimal TotalPrice => Quantity * Price;
    }
}