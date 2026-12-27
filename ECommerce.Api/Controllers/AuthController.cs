using ECommerce.Application;
using ECommerce.Domain;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IUserRepository users, ISecurityService security) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request)
    {
        var user = new User
        {
            Email = request.Email.Trim().ToLowerInvariant(),
            PasswordHash = security.HashPassword(request.Password),
            FullName = request.FullName.Trim(),
            Phone = request.Phone
        };

        return await users.CreateAsync(user)
            ? StatusCode(201, new { message = "Đăng ký thành công" })
            : Conflict(new { message = "Email đã được sử dụng" });
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await users.GetByEmailAsync(request.Email.Trim().ToLowerInvariant());
        if (user is null || !user.IsActive || !security.VerifyPassword(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Sai email hoặc mật khẩu" });

        return Ok(new { accessToken = security.CreateAccessToken(user), expiresIn = 900, role = user.Role });
    }
}