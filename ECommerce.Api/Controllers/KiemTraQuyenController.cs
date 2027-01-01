using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/test")]
public class KiemTraQuyenController : ControllerBase
{
    // Đăng nhập là được
    [Authorize]
    [HttpGet("me")]
    public IActionResult ThongTin() => Ok(new
    {
        email = User.FindFirst("email")?.Value,
        role = User.FindFirst("role")?.Value
    });

    // Chỉ ADMIN
    [Authorize(Roles = "ADMIN")]
    [HttpGet("admin")]
    public IActionResult QuanTri() => Ok(new { message = "Xin chào quản trị viên" });

    // ADMIN hoặc TECH
    [Authorize(Roles = "ADMIN,TECH")]
    [HttpGet("tech")]
    public IActionResult KyThuat() => Ok(new { message = "Khu vực kỹ thuật" });
}