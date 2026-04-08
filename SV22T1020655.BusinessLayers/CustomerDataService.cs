// ==========================================================
// THÔNG TIN DỰ ÁN - NHÓM 11
// Tác giả: ĐÀO VĂN LỢI
// ==========================================================
using SV22T1020655.DataLayers;
using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.DataLayers.SQLServer;
using SV22T1020655.Models.Common;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using SV22T1020655.BusinessLayers;
// Sử dụng thống nhất Partner để có thuộc tính Password và tránh nhầm lẫn
using CustomerModel = SV22T1020655.Models.Partner.Customer;

namespace SV22T1020655.BusinessLayers
{
    public static class CustomerDataService
    {
        private static readonly ICustomerRepository customerDB;

        static CustomerDataService()
        {
            customerDB = new CustomerRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Đăng ký tài khoản khách hàng mới
        /// </summary>
        public static async Task<int> RegisterAsync(CustomerModel data)
        {
            // 1. Kiểm tra email đã tồn tại chưa để tránh lỗi SqlException (Unique Key)
            var existing = await customerDB.GetByEmailAsync(data.Email ?? "");
            if (existing != null)
                return -1; // Trả về -1 nếu email đã tồn tại

            // 2. Mã hóa mật khẩu MD5 trước khi lưu vào database
            if (!string.IsNullOrEmpty(data.Password))
            {
                data.Password = PasswordExtensions.ToMd5(data.Password);
            }

            // 3. Gán giá trị mặc định cho các trường để tránh lỗi NULL trong SQL
            data.IsLocked = false;
            if (string.IsNullOrEmpty(data.ContactName))
                data.ContactName = data.CustomerName ?? "";

            data.Province = data.Province ?? "";
            data.Address = data.Address ?? "";
            data.Phone = data.Phone ?? "";

            return await customerDB.AddAsync(data);
        }

        /// <summary>
        /// Danh sách khách hàng có phân trang
        /// </summary>
        public static async Task<List<CustomerModel>> ListAsync(int page = 1, int pageSize = 0, string searchValue = "")
        {
            var input = new PaginationSearchInput() { Page = page, PageSize = pageSize, SearchValue = searchValue ?? "" };
            var result = await customerDB.ListAsync(input);

            return result.DataItems.Select(item => new CustomerModel
            {
                CustomerID = item.CustomerID,
                CustomerName = item.CustomerName ?? "",
                ContactName = item.ContactName ?? "",
                Province = item.Province ?? "",
                Address = item.Address ?? "",
                Phone = item.Phone ?? "",
                Email = item.Email ?? "",
                Password = item.Password ?? "",
                IsLocked = item.IsLocked == true
            }).ToList();
        }

        /// <summary>
        /// Lấy thông tin một khách hàng
        /// </summary>
        public static async Task<CustomerModel?> GetCustomerAsync(int customerID)
        {
            var item = await customerDB.GetAsync(customerID);
            if (item == null) return null;

            return new CustomerModel
            {
                CustomerID = item.CustomerID,
                CustomerName = item.CustomerName ?? "",
                ContactName = item.ContactName ?? "",
                Province = item.Province ?? "",
                Address = item.Address ?? "",
                Phone = item.Phone ?? "",
                Email = item.Email ?? "",
                Password = item.Password ?? "",
                IsLocked = item.IsLocked == true
            };
        }

        /// <summary>
        /// Cập nhật thông tin khách hàng
        /// </summary>
        public static async Task<bool> UpdateCustomerAsync(CustomerModel data)
        {
            // Nếu cập nhật có kèm mật khẩu mới thì mã hóa, không thì giữ nguyên
            // (Tùy thuộc vào logic trang Profile của bạn)
            return await customerDB.UpdateAsync(data);
        }

        public static async Task<bool> DeleteAsync(int id)
        {
            return await customerDB.DeleteAsync(id);
        }

        public static async Task<bool> IsUsedAsync(int id)
        {
            return await customerDB.IsUsedAsync(id);
        }

        public static async Task<bool> ValidateEmailAsync(string email, int id = 0)
        {
            return await customerDB.ValidateEmailAsync(email, id);
        }
    }
}