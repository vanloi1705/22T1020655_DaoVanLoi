using SV22T1020655.Models.DataDictionary;
using SV22T1020655.Models.Partner;

namespace SV22T1020655.Shop.Models
{
    public class ProfileViewModel
    {
        public Customer Customer { get; set; } = new();
        public List<Province> Provinces { get; set; } = new();
    }
}
