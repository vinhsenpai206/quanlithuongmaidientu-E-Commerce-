using ECommerce.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api")]
[Authorize(Roles = "ADMIN")]
public class InventoryController(IInventoryRepository inventory) : ControllerBase
{
    private long UserId => long.Parse(User.FindFirst("sub")!.Value);

    [HttpPost("products/{productId:long}/variants")]
    public async Task<IActionResult> AddVariant(long productId, VariantRequest request) =>
        await inventory.AddVariantAsync(productId, request, UserId) switch
        {
            null => NotFound(new { message = "Không tìm thấy sản phẩm" }),
            -1 => Conflict(new { message = "SKU đã tồn tại" }),
            { } id => StatusCode(201, new { id })
        };

    [HttpPost("variants/{variantId:long}/stock")]
    public async Task<IActionResult> Import(long variantId, StockRequest request) =>
        await inventory.ImportAsync(variantId, request.Quantity, UserId) is { } total
            ? Ok(new { quantity = total })
            : NotFound(new { message = "Không tìm thấy biến thể" });
}