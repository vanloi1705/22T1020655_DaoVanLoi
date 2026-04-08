using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.Models.Security;

namespace SV22T1020655.DataLayers.SQLServer
{
    public class UserAccountRepository : IUserAccountRepository
    {
        private readonly string _connectionString;

        public UserAccountRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<UserAccount?> AuthenticateAsync(string userName, string password)
        {
            using var connection = new SqlConnection(_connectionString);

            var account = await connection.QueryFirstOrDefaultAsync<UserAccount>(
                @"
                SELECT TOP 1 *
                FROM
                (
                    SELECT 
                        CAST(EmployeeID AS NVARCHAR(50)) AS UserId,
                        LTRIM(RTRIM(Email)) AS UserName,
                        FullName AS DisplayName,
                        LTRIM(RTRIM(Email)) AS Email,
                        ISNULL(Photo, 'nophoto.png') AS Photo,
                        ISNULL(NULLIF(LTRIM(RTRIM(RoleNames)), ''), 'employee') AS RoleNames
                    FROM Employees
                    WHERE LTRIM(RTRIM(Email)) = LTRIM(RTRIM(@userName))
                          AND Password = @password
                          AND IsWorking = 1

                    UNION ALL

                    SELECT 
                        CAST(CustomerID AS NVARCHAR(50)) AS UserId,
                        LTRIM(RTRIM(Email)) AS UserName,
                        CustomerName AS DisplayName,
                        LTRIM(RTRIM(Email)) AS Email,
                        'nophoto.png' AS Photo,
                        'customer' AS RoleNames
                    FROM Customers
                    WHERE LTRIM(RTRIM(Email)) = LTRIM(RTRIM(@userName))
                          AND Password = @password
                          AND (IsLocked = 0 OR IsLocked IS NULL)
                ) AS u",
                new { userName, password });

            return account;
        }

        public async Task<bool> ChangePasswordAsync(string userName, string oldPassword, string newPassword)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(@"
                UPDATE Employees
                SET Password = @newPassword
                WHERE LTRIM(RTRIM(Email)) = LTRIM(RTRIM(@userName))
                  AND Password = @oldPassword;

                UPDATE Customers
                SET Password = @newPassword
                WHERE LTRIM(RTRIM(Email)) = LTRIM(RTRIM(@userName))
                  AND Password = @oldPassword;",
                new { userName, oldPassword, newPassword });

            return rows > 0;
        }

        public async Task<bool> ResetPasswordAsync(string userName, string newPassword)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(@"
                UPDATE Employees
                SET Password = @newPassword
                WHERE LTRIM(RTRIM(Email)) = LTRIM(RTRIM(@userName));",
                new { userName, newPassword });

            return rows > 0;
        }

        public async Task<string> GetEmployeeRolesAsync(int employeeID)
        {
            using var connection = new SqlConnection(_connectionString);

            string? roles = await connection.QueryFirstOrDefaultAsync<string>(@"
                SELECT RoleNames
                FROM Employees
                WHERE EmployeeID = @employeeID", new { employeeID });

            return string.IsNullOrWhiteSpace(roles) ? "employee" : roles.Trim().ToLower();
        }

        public async Task<bool> SaveEmployeeRolesAsync(int employeeID, string roleNames)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(@"
                UPDATE Employees
                SET RoleNames = @roleNames
                WHERE EmployeeID = @employeeID",
                new
                {
                    employeeID,
                    roleNames = string.IsNullOrWhiteSpace(roleNames) ? "employee" : roleNames.Trim().ToLower()
                });

            return rows > 0;
        }
    }
}