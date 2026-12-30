using Dapper;
using ECommerce.Application;
using Microsoft.Data.SqlClient;

namespace ECommerce.Infrastructure;

public class RefreshTokenRepository(string connectionString) : IRefreshTokenRepository
{
    public async Task AddAsync(long userId, string tokenHash, DateTimeOffset expiresAt)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.ExecuteAsync(
            "INSERT INTO refresh_tokens (user_id, token_hash, expires_at) VALUES (@userId, @tokenHash, @expiresAt)",
            new { userId, tokenHash, expiresAt });
    }

    public async Task<long?> RevokeAsync(string tokenHash)
    {
        const string sql = """
            UPDATE refresh_tokens SET revoked_at = SYSDATETIMEOFFSET()
            OUTPUT inserted.user_id
            WHERE token_hash = @tokenHash AND revoked_at IS NULL AND expires_at > SYSDATETIMEOFFSET()
            """;
        await using var connection = new SqlConnection(connectionString);
        return await connection.QuerySingleOrDefaultAsync<long?>(sql, new { tokenHash });
    }
}