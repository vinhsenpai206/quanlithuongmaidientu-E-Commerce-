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

public interface ISecurityService
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string hash);
    string CreateAccessToken(User user);
}