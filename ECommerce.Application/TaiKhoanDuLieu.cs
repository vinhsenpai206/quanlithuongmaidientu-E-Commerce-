using System.ComponentModel.DataAnnotations;
using ECommerce.Domain;

namespace ECommerce.Application;

public class RegisterRequest
{
    [Required, EmailAddress, StringLength(255)]
    public string Email { get; set; } = "";
    [Required, StringLength(72, MinimumLength = 8)]
    public string Password { get; set; } = "";
    [Required, StringLength(150)]
    public string FullName { get; set; } = "";
    [StringLength(20)]
    public string? Phone { get; set; }
}

public class LoginRequest
{
    [Required, EmailAddress]
    public string Email { get; set; } = "";
    [Required]
    public string Password { get; set; } = "";
}

public class RefreshRequest
{
    [Required]
    public string RefreshToken { get; set; } = "";
}

public record AuthResult(string AccessToken, int ExpiresIn, string RefreshToken, string Role);

public interface ISecurityService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    string CreateAccessToken(User user);
    string CreateRefreshToken();
    string HashToken(string token);
}

public interface IRefreshTokenRepository
{
    Task AddAsync(long userId, string tokenHash, DateTimeOffset expiresAt);
    Task<long?> RevokeAsync(string tokenHash);
}