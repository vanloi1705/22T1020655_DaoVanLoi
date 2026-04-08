using SV22T1020655.Models.DataDictionary;
using SV22T1020655.Models.Partner;

namespace SV22T1020655.Shop.Models
{
    public class CheckoutViewModel
    {
        public List<CartItem> CartItems { get; set; } = new();
        public string DeliveryProvince { get; set; } = "";
        public string DeliveryAddress { get; set; } = "";
        public string ReceiverName { get; set; } = "";
        public string Phone { get; set; } = "";
        public Customer? Customer { get; set; }
        public List<Province> Provinces { get; set; } = new();
    }
}
