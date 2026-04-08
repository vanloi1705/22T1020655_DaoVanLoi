using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.Models.Common;
using SV22T1020655.Models.Sales;

namespace SV22T1020655.DataLayers.SQLServer
{
    public class OrderRepository : IOrderRepository
    {
        private readonly string _connectionString;

        public OrderRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<OrderViewInfo>> ListAsync(OrderSearchInput input)
        {
            using var connection = new SqlConnection(_connectionString);

            var sqlWhere = " WHERE 1=1 ";
            var parameters = new DynamicParameters();

            if (!string.IsNullOrWhiteSpace(input.SearchValue))
            {
                sqlWhere += @" AND (
                        c.CustomerName LIKE @keyword OR
                        c.Phone LIKE @keyword
                    )";
                parameters.Add("keyword", $"%{input.SearchValue}%");
            }

            if (input.CustomerID > 0)
            {
                sqlWhere += " AND o.CustomerID = @customerID ";
                parameters.Add("customerID", input.CustomerID);
            }

            if ((int)input.Status != 0)
            {
                sqlWhere += " AND o.Status = @status ";
                parameters.Add("status", (int)input.Status);
            }

            if (input.DateFrom.HasValue)
            {
                sqlWhere += " AND o.OrderTime >= @dateFrom ";
                parameters.Add("dateFrom", input.DateFrom.Value.Date);
            }

            if (input.DateTo.HasValue)
            {
                sqlWhere += " AND o.OrderTime < @dateTo ";
                parameters.Add("dateTo", input.DateTo.Value.Date.AddDays(1));
            }

            parameters.Add("offset", input.Offset);
            parameters.Add("pagesize", input.PageSize);

            var countSql = $@"
                SELECT COUNT(*)
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                {sqlWhere}";

            int rowCount = await connection.ExecuteScalarAsync<int>(countSql, parameters);

            var dataSql = $@"
                SELECT 
                    o.*,
                    c.CustomerName,
                    c.ContactName AS CustomerContactName,
                    c.Email AS CustomerEmail,
                    c.Phone AS CustomerPhone,
                    c.Address AS CustomerAddress,
                    s.ShipperName,
                    s.Phone AS ShipperPhone,
                    e.FullName AS EmployeeName,
                    ISNULL((SELECT SUM(od.Quantity * od.SalePrice) FROM OrderDetails od WHERE od.OrderID = o.OrderID), 0) AS TotalAmount
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                {sqlWhere}
                ORDER BY o.OrderTime DESC";

            if (input.PageSize > 0)
            {
                dataSql += @"
                    OFFSET @offset ROWS
                    FETCH NEXT @pagesize ROWS ONLY";
            }

            var data = await connection.QueryAsync<OrderViewInfo>(dataSql, parameters);

            return new PagedResult<OrderViewInfo>()
            {
                Page = input.Page,
                PageSize = input.PageSize,
                RowCount = rowCount,
                DataItems = data.ToList()
            };
        }

        public async Task<OrderViewInfo?> GetAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            return await connection.QueryFirstOrDefaultAsync<OrderViewInfo>(
                @"SELECT o.*, c.CustomerName, c.ContactName AS CustomerContactName, c.Email AS CustomerEmail, 
                    c.Phone AS CustomerPhone, c.Address AS CustomerAddress, e.FullName AS EmployeeName,
                    s.ShipperName, s.Phone AS ShipperPhone,
                    ISNULL((SELECT SUM(od.Quantity * od.SalePrice) FROM OrderDetails od WHERE od.OrderID = o.OrderID), 0) AS TotalAmount
                  FROM Orders o
                    LEFT JOIN Customers c ON o.CustomerID = c.CustomerID
                    LEFT JOIN Employees e ON o.EmployeeID = e.EmployeeID
                    LEFT JOIN Shippers s ON o.ShipperID = s.ShipperID
                  WHERE o.OrderID = @orderID",
                new { orderID }
            );
        }

        public async Task<int> AddAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            string sql = @"INSERT INTO Orders
                           (CustomerID, OrderTime, DeliveryProvince, DeliveryAddress,
                            EmployeeID, AcceptTime, ShipperID, ShippedTime,
                            FinishedTime, Status)
                           VALUES
                           (@CustomerID, @OrderTime, @DeliveryProvince, @DeliveryAddress,
                            @EmployeeID, @AcceptTime, @ShipperID, @ShippedTime,
                            @FinishedTime, @Status);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Order data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"UPDATE Orders
                  SET CustomerID = @CustomerID,
                      OrderTime = @OrderTime,
                      DeliveryProvince = @DeliveryProvince,
                      DeliveryAddress = @DeliveryAddress,
                      EmployeeID = @EmployeeID,
                      AcceptTime = @AcceptTime,
                      ShipperID = @ShipperID,
                      ShippedTime = @ShippedTime,
                      FinishedTime = @FinishedTime,
                      Status = @Status
                  WHERE OrderID = @OrderID", data);

            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"DELETE FROM Orders
                  WHERE OrderID = @orderID",
                new { orderID });

            return rows > 0;
        }

        public async Task<List<OrderDetailViewInfo>> ListDetailsAsync(int orderID)
        {
            using var connection = new SqlConnection(_connectionString);

            var data = await connection.QueryAsync<OrderDetailViewInfo>(
                @"SELECT d.*, p.ProductName, p.Unit, ISNULL(p.Photo, 'nophoto.png') AS Photo
                  FROM OrderDetails d
                  JOIN Products p ON d.ProductID = p.ProductID
                  WHERE d.OrderID = @orderID",
                new { orderID });

            return data.ToList();
        }

        public async Task<OrderDetailViewInfo?> GetDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            return await connection.QueryFirstOrDefaultAsync<OrderDetailViewInfo>(
                @"SELECT d.*, p.ProductName, p.Unit, ISNULL(p.Photo, 'nophoto.png') AS Photo
                  FROM OrderDetails d
                  JOIN Products p ON d.ProductID = p.ProductID
                  WHERE d.OrderID = @orderID AND d.ProductID = @productID",
                new { orderID, productID });
        }

        public async Task<bool> AddDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"INSERT INTO OrderDetails(OrderID, ProductID, Quantity, SalePrice)
                  VALUES(@OrderID, @ProductID, @Quantity, @SalePrice)", data);

            return rows > 0;
        }

        public async Task<bool> UpdateDetailAsync(OrderDetail data)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"UPDATE OrderDetails
                  SET Quantity = @Quantity,
                      SalePrice = @SalePrice
                  WHERE OrderID = @OrderID
                    AND ProductID = @ProductID", data);

            return rows > 0;
        }

        public async Task<bool> DeleteDetailAsync(int orderID, int productID)
        {
            using var connection = new SqlConnection(_connectionString);

            int rows = await connection.ExecuteAsync(
                @"DELETE FROM OrderDetails
                  WHERE OrderID = @orderID
                    AND ProductID = @productID",
                new { orderID, productID });

            return rows > 0;
        }
    }
}