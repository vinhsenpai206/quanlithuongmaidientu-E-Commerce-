using ECommerce.Application;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AuthService auth) : ControllerBase
{
    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterRequest request) =>
        await auth.RegisterAsync(request)
            ? StatusCode(201, new { message = "Đăng ký thành công" })
            : Conflict(new { message = "Email đã được sử dụng" });

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request) =>
        await auth.LoginAsync(request) is { } result
            ? Ok(result)
            : Unauthorized(new { message = "Sai email hoặc mật khẩu" });

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request) =>
        await auth.RefreshAsync(request.RefreshToken) is { } result
            ? Ok(result)
            : Unauthorized(new { message = "Refresh token không hợp lệ" });

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request)
    {
        await auth.LogoutAsync(request.RefreshToken);
        return NoContent();
    }
}