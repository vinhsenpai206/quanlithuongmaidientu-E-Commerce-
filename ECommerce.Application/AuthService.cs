using ECommerce.Domain;

namespace ECommerce.Application;

public class AuthService(IUserRepository users, IRefreshTokenRepository tokens, ISecurityService security)
{
    public Task<bool> RegisterAsync(RegisterRequest r) => users.CreateAsync(new User
    {
        Email = r.Email.Trim().ToLowerInvariant(),
        PasswordHash = security.HashPassword(r.Password),
        FullName = r.FullName.Trim(),
        Phone = r.Phone
    });

    public async Task<AuthResult?> LoginAsync(LoginRequest r)
    {
        var user = await users.GetByEmailAsync(r.Email.Trim().ToLowerInvariant());
        if (user is null || !user.IsActive || !security.VerifyPassword(r.Password, user.PasswordHash))
            return null;
        return await IssueAsync(user);
    }

    // Mỗi refresh token chỉ dùng được một lần
    public async Task<AuthResult?> RefreshAsync(string refreshToken)
    {
        var userId = await tokens.RevokeAsync(security.HashToken(refreshToken));
        if (userId is null) return null;
        var user = await users.GetByIdAsync(userId.Value);
        return user is { IsActive: true } ? await IssueAsync(user) : null;
    }

    public async Task LogoutAsync(string refreshToken)
    {
        var userId = await tokens.RevokeAsync(security.HashToken(refreshToken));
        if (userId is not null) await users.IncrementTokenVersionAsync(userId.Value);
    }

    private async Task<AuthResult> IssueAsync(User user)
    {
        var refresh = security.CreateRefreshToken();
        await tokens.AddAsync(user.Id, security.HashToken(refresh), DateTimeOffset.UtcNow.AddDays(7));
        return new AuthResult(security.CreateAccessToken(user), 900, refresh, user.Role);
    }
}