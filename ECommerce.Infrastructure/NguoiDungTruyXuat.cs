using Dapper;
using ECommerce.Application;
using ECommerce.Domain;
using Microsoft.Data.SqlClient;

namespace ECommerce.Infrastructure;

public class UserRepository(string connectionString) : IUserRepository
{
    private const string SelectUser = """
        SELECT id AS Id, email AS Email, password_hash AS PasswordHash,
               full_name AS FullName, phone AS Phone, role AS Role,
               is_active AS IsActive, token_version AS TokenVersion
        FROM users
        """;

    public async Task<User?> GetByEmailAsync(string email)
    {
        await using var connection = new SqlConnection(connectionString);
        return await connection.QuerySingleOrDefaultAsync<User>(
            SelectUser + " WHERE email = @Email", new { Email = email });
    }

    public async Task<User?> GetByIdAsync(long id)
    {
        await using var connection = new SqlConnection(connectionString);
        return await connection.QuerySingleOrDefaultAsync<User>(
            SelectUser + " WHERE id = @Id", new { Id = id });
    }

    public async Task<bool> CreateAsync(User user)
    {
        const string sql = """
            INSERT INTO users (email, password_hash, full_name, phone)
            VALUES (@Email, @PasswordHash, @FullName, @Phone)
            """;

        await using var connection = new SqlConnection(connectionString);
        try
        {
            await connection.ExecuteAsync(sql, user);
            return true;
        }
        catch (SqlException ex) when (ex.Number is 2627 or 2601) // trùng email
        {
            return false;
        }
    }

    public async Task IncrementTokenVersionAsync(long id)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.ExecuteAsync(
            "UPDATE users SET token_version = token_version + 1 WHERE id = @Id", new { Id = id });
    }
}