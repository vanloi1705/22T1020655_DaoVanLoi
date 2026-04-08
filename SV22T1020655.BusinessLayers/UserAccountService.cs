using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.DataLayers.SQLServer;
using SV22T1020655.Models.Security;

namespace SV22T1020655.BusinessLayers
{
    public static class UserAccountService
    {
        private static readonly IUserAccountRepository accountDB;

        static UserAccountService()
        {
            accountDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        public static async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            return await accountDB.AuthenticateAsync(userName, password.ToMD5());
        }

        public static async Task<bool> ChangePasswordAsync(string userName, string oldPassword, string newPassword)
        {
            var checkOld = await accountDB.AuthenticateAsync(userName, oldPassword.ToMD5());
            if (checkOld == null)
                return false;

            return await accountDB.ChangePasswordAsync(userName, oldPassword.ToMD5(), newPassword.ToMD5());
        }

        public static async Task<bool> ResetPasswordAsync(string userName, string newPassword)
        {
            return await accountDB.ResetPasswordAsync(userName, newPassword.ToMD5());
        }

        public static async Task<string> GetEmployeeRolesAsync(int employeeID)
        {
            return await accountDB.GetEmployeeRolesAsync(employeeID);
        }

        public static async Task<bool> SaveEmployeeRolesAsync(int employeeID, IEnumerable<string> roles)
        {
            var normalized = string.Join(",",
                (roles ?? Enumerable.Empty<string>())
                .Select(x => x?.Trim().ToLower())
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct());

            return await accountDB.SaveEmployeeRolesAsync(employeeID, normalized);
        }
    }
}