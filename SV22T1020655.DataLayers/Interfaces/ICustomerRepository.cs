using SV22T1020655.Models.Partner;
using SV22T1020655.Models.Common;
using System.Threading.Tasks;

namespace SV22T1020655.DataLayers.Interfaces
{
    /// <summary>
    /// Định nghĩa các phép xử lý dữ liệu trên Customer
    /// </summary>
    public interface ICustomerRepository : IGenericRepository<Customer>
    {
        // Khai báo tường minh để ép kiểu bool chuẩn, sửa lỗi CS0266
        new Task<bool> UpdateAsync(Customer data);
        new Task<bool> DeleteAsync(int id);
        new Task<bool> IsUsedAsync(int id);

        /// <summary>
        /// Kiểm tra xem một địa chỉ email có hợp lệ hay không?
        /// </summary>
        Task<bool> ValidateEmailAsync(string email, int id = 0);
        Task<Customer?> GetByEmailAsync(string email);
    }
}