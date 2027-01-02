using Dapper;
using ECommerce.Application;
using Microsoft.Data.SqlClient;

namespace ECommerce.Infrastructure;

public class ProductRepository(string connectionString) : IProductRepository
{
    public async Task<PagedResult> GetAllAsync(string? search, long? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize)
    {
        const string query = """
            SELECT p.id AS Id, p.name AS Name, c.name AS CategoryName, MIN(v.price) AS MinPrice
            FROM products p
            JOIN categories c ON c.id = p.category_id
            LEFT JOIN product_variants v ON v.product_id = p.id AND v.is_active = 1
            WHERE p.is_active = 1
              AND (@search IS NULL OR CHARINDEX(@search, p.name) > 0)
              AND (@categoryId IS NULL OR c.id = @categoryId OR c.parent_id = @categoryId)
            GROUP BY p.id, p.name, c.name
            HAVING (@minPrice IS NULL OR MIN(v.price) >= @minPrice)
               AND (@maxPrice IS NULL OR MIN(v.price) <= @maxPrice)
            """;
        var args = new { search, categoryId, minPrice, maxPrice, skip = (page - 1) * pageSize, pageSize };

        await using var connection = new SqlConnection(connectionString);
        var total = await connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM ({query}) t", args);
        var items = await connection.QueryAsync<ProductSummary>(
            query + " ORDER BY p.id OFFSET @skip ROWS FETCH NEXT @pageSize ROWS ONLY", args);

        return new PagedResult { Items = items, Page = page, PageSize = pageSize, Total = total };
    }

    public async Task<ProductDetail?> GetByIdAsync(long id)
    {
        await using var connection = new SqlConnection(connectionString);
        var product = await connection.QuerySingleOrDefaultAsync<ProductDetail>("""
            SELECT p.id AS Id, p.name AS Name, c.name AS CategoryName, p.description AS Description
            FROM products p JOIN categories c ON c.id = p.category_id
            WHERE p.id = @id AND p.is_active = 1
            """, new { id });
        if (product is null) return null;

        var variants = await connection.QueryAsync<ProductVariant>("""
            SELECT v.id AS Id, v.sku AS Sku, v.size AS Size, v.color AS Color, v.price AS Price,
                   ISNULL(i.quantity - i.reserved, 0) AS Available
            FROM product_variants v LEFT JOIN inventories i ON i.variant_id = v.id
            WHERE v.product_id = @id AND v.is_active = 1
            """, new { id });
        product.Variants = variants.ToList();
        return product;
    }

    public async Task<(SaveStatus Status, long Id)> SaveAsync(long? id, ProductRequest r)
    {
        var sql = id is null
            ? """
              INSERT INTO products (category_id, name, slug, description)
              OUTPUT inserted.id
              VALUES (@CategoryId, @Name, @Slug, @Description)
              """
            : """
              UPDATE products SET category_id = @CategoryId, name = @Name, slug = @Slug, description = @Description
              OUTPUT inserted.id
              WHERE id = @id AND is_active = 1
              """;
        await using var connection = new SqlConnection(connectionString);
        try
        {
            var savedId = await connection.QuerySingleOrDefaultAsync<long?>(
                sql, new { id, r.CategoryId, r.Name, r.Slug, r.Description });
            return savedId is null ? (SaveStatus.NotFound, 0) : (SaveStatus.Ok, savedId.Value);
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return (SaveStatus.DuplicateSlug, 0);
        }
        catch (SqlException ex) when (ex.Number == 547)
        {
            return (SaveStatus.BadCategory, 0);
        }
    }

    public async Task<bool> HideAsync(long id)
    {
        await using var connection = new SqlConnection(connectionString);
        return await connection.ExecuteAsync(
            "UPDATE products SET is_active = 0 WHERE id = @id AND is_active = 1", new { id }) > 0;
    }
}