using SV22T1020655.Models.Security;

namespace SV22T1020655.DataLayers.Interfaces
{
    public interface IUserAccountRepository
    {
        Task<UserAccount?> AuthenticateAsync(string userName, string password);
        Task<bool> ChangePasswordAsync(string userName, string oldPassword, string newPassword);
        Task<bool> ResetPasswordAsync(string userName, string newPassword);
        Task<string> GetEmployeeRolesAsync(int employeeID);
        Task<bool> SaveEmployeeRolesAsync(int employeeID, string roleNames);
    }
}