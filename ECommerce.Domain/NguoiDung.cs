namespace ECommerce.Domain;

public class User
{
    public long Id { get; set; }
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string FullName { get; set; } = "";
    public string? Phone { get; set; }
    public string Role { get; set; } = "USER";
    public bool IsActive { get; set; }
    public int TokenVersion { get; set; }
}