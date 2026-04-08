using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020655.DataLayers.Interfaces;
using SV22T1020655.Models.Catalog;
using SV22T1020655.Models.Common;

namespace SV22T1020655.DataLayers.SQLServer
{
    public class ProductRepository : IProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task<PagedResult<Product>> ListAsync(ProductSearchInput input)
        {
            var result = new PagedResult<Product>()
            {
                Page = input.Page,
                PageSize = input.PageSize
            };

            using var connection = new SqlConnection(_connectionString);

            string where = @"WHERE (@SearchValue = N'' OR p.ProductName LIKE N'%' + @SearchValue + N'%')
                     AND (@CategoryID = 0 OR p.CategoryID = @CategoryID)
                     AND (@SupplierID = 0 OR p.SupplierID = @SupplierID)
                     AND (@MinPrice <= 0 OR p.Price >= @MinPrice)
                     AND (@MaxPrice <= 0 OR p.Price <= @MaxPrice)";

            string countSql = $@"
        SELECT COUNT(*)
        FROM Products p
        {where};";

            result.RowCount = await connection.ExecuteScalarAsync<int>(countSql, new
            {
                input.SearchValue,
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice
            });

            string dataSql = $@"
        SELECT *
        FROM Products p
        {where}
        ORDER BY p.ProductName
        OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

            var data = await connection.QueryAsync<Product>(dataSql, new
            {
                input.SearchValue,
                input.CategoryID,
                input.SupplierID,
                input.MinPrice,
                input.MaxPrice,
                Offset = (input.Page - 1) * input.PageSize,
                input.PageSize
            });

            result.DataItems = data.ToList();
            return result;
        }

        public async Task<Product?> GetAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<Product>(
                @"SELECT * FROM Products WHERE ProductID = @productID",
                new { productID });
        }

        public async Task<int> AddAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO Products (ProductName, ProductDescription, SupplierID, CategoryID,
                                                Unit, Price, Photo, IsSelling)
                           VALUES (@ProductName, @ProductDescription, @SupplierID, @CategoryID,
                                   @Unit, @Price, @Photo, @IsSelling);
                           SELECT CAST(SCOPE_IDENTITY() AS INT);";

            return await connection.ExecuteScalarAsync<int>(sql, data);
        }

        public async Task<bool> UpdateAsync(Product data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE Products
                  SET ProductName = @ProductName,
                      ProductDescription = @ProductDescription,
                      SupplierID = @SupplierID,
                      CategoryID = @CategoryID,
                      Unit = @Unit,
                      Price = @Price,
                      Photo = @Photo,
                      IsSelling = @IsSelling
                  WHERE ProductID = @ProductID", data);

            return rows > 0;
        }

        public async Task<bool> DeleteAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            await connection.OpenAsync();
            using var transaction = connection.BeginTransaction();

            try
            {
                await connection.ExecuteAsync(
                    "DELETE FROM ProductAttributes WHERE ProductID = @ProductID",
                    new { ProductID = productID }, transaction);

                await connection.ExecuteAsync(
                    "DELETE FROM ProductPhotos WHERE ProductID = @ProductID",
                    new { ProductID = productID }, transaction);

                await connection.ExecuteAsync(
                    "DELETE FROM OrderDetails WHERE ProductID = @ProductID",
                    new { ProductID = productID }, transaction);

                int rows = await connection.ExecuteAsync(
                    "DELETE FROM Products WHERE ProductID = @ProductID",
                    new { ProductID = productID }, transaction);

                transaction.Commit();
                return rows > 0;
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        public async Task<bool> IsUsedAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            int count = await connection.ExecuteScalarAsync<int>(
                @"SELECT COUNT(*) FROM OrderDetails WHERE ProductID = @productID",
                new { productID });

            return count > 0;
        }

        public async Task<List<ProductAttribute>> ListAttributesAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var data = await connection.QueryAsync<ProductAttribute>(
                @"SELECT * FROM ProductAttributes WHERE ProductID = @productID ORDER BY DisplayOrder",
                new { productID });

            return data.ToList();
        }

        public async Task<ProductAttribute?> GetAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductAttribute>(
                @"SELECT * FROM ProductAttributes WHERE AttributeID = @attributeID",
                new { attributeID });
        }

        public async Task<long> AddAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductAttributes(ProductID, AttributeName, AttributeValue, DisplayOrder)
                           VALUES(@ProductID, @AttributeName, @AttributeValue, @DisplayOrder);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdateAttributeAsync(ProductAttribute data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductAttributes
                  SET AttributeName = @AttributeName,
                      AttributeValue = @AttributeValue,
                      DisplayOrder = @DisplayOrder
                  WHERE AttributeID = @AttributeID", data);

            return rows > 0;
        }

        public async Task<bool> DeleteAttributeAsync(long attributeID)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"DELETE FROM ProductAttributes WHERE AttributeID = @attributeID",
                new { attributeID });

            return rows > 0;
        }

        public async Task<List<ProductPhoto>> ListPhotosAsync(int productID)
        {
            using var connection = new SqlConnection(_connectionString);
            var data = await connection.QueryAsync<ProductPhoto>(
                @"SELECT * FROM ProductPhotos WHERE ProductID = @productID ORDER BY DisplayOrder",
                new { productID });

            return data.ToList();
        }

        public async Task<ProductPhoto?> GetPhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            return await connection.QueryFirstOrDefaultAsync<ProductPhoto>(
                @"SELECT * FROM ProductPhotos WHERE PhotoID = @photoID",
                new { photoID });
        }

        public async Task<long> AddPhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            string sql = @"INSERT INTO ProductPhotos(ProductID, Photo, Description, DisplayOrder, IsHidden)
                           VALUES(@ProductID, @Photo, @Description, @DisplayOrder, @IsHidden);
                           SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            return await connection.ExecuteScalarAsync<long>(sql, data);
        }

        public async Task<bool> UpdatePhotoAsync(ProductPhoto data)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"UPDATE ProductPhotos
                  SET Photo = @Photo,
                      Description = @Description,
                      DisplayOrder = @DisplayOrder,
                      IsHidden = @IsHidden
                  WHERE PhotoID = @PhotoID", data);

            return rows > 0;
        }

        public async Task<bool> DeletePhotoAsync(long photoID)
        {
            using var connection = new SqlConnection(_connectionString);
            int rows = await connection.ExecuteAsync(
                @"DELETE FROM ProductPhotos WHERE PhotoID = @photoID",
                new { photoID });

            return rows > 0;
        }
    }
}