using Dapper;
using ECommerce.Application;
using Microsoft.Data.SqlClient;

namespace ECommerce.Infrastructure;

public class InventoryRepository(string connectionString) : IInventoryRepository
{
    private const string LogImport =
        "INSERT INTO inventory_transactions (variant_id, type, quantity, created_by) VALUES (@variantId, 'IMPORT', @quantity, @userId)";

    public async Task<long?> AddVariantAsync(long productId, VariantRequest r, long userId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        try
        {
            var id = await connection.QuerySingleOrDefaultAsync<long?>("""
                INSERT INTO product_variants (product_id, sku, size, color, price)
                OUTPUT inserted.id
                SELECT id, @Sku, @Size, @Color, @Price FROM products WHERE id = @productId AND is_active = 1
                """, new { productId, r.Sku, r.Size, r.Color, r.Price }, tx);
            if (id is null) return null;

            await connection.ExecuteAsync(
                "INSERT INTO inventories (variant_id, quantity) VALUES (@id, @Quantity)", new { id, r.Quantity }, tx);
            if (r.Quantity > 0)
                await connection.ExecuteAsync(LogImport, new { variantId = id, quantity = r.Quantity, userId }, tx);

            await tx.CommitAsync();
            return id;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601)
        {
            return -1;
        }
    }

    public async Task<int?> ImportAsync(long variantId, int quantity, long userId)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();

        var total = await connection.QuerySingleOrDefaultAsync<int?>(
            "UPDATE inventories SET quantity = quantity + @quantity OUTPUT inserted.quantity WHERE variant_id = @variantId",
            new { variantId, quantity }, tx);
        if (total is null) return null;

        await connection.ExecuteAsync(LogImport, new { variantId, quantity, userId }, tx);
        await tx.CommitAsync();
        return total;
    }
}