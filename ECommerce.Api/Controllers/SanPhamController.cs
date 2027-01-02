using ECommerce.Application;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ECommerce.Api.Controllers;

[ApiController]
[Route("api/products")]
public class ProductsController(IProductRepository products) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(string? search, long? categoryId,
        decimal? minPrice, decimal? maxPrice, int page = 1, int pageSize = 10) =>
        Ok(await products.GetAllAsync(search, categoryId, minPrice, maxPrice,
            Math.Clamp(page, 1, 100000), Math.Clamp(pageSize, 1, 50)));

    [HttpGet("{id:long}")]
    public async Task<IActionResult> GetById(long id) =>
        await products.GetByIdAsync(id) is { } product
            ? Ok(product)
            : NotFound(new { message = "Không tìm thấy sản phẩm" });

    [Authorize(Roles = "ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create(ProductRequest request) =>
        ToResult(await products.SaveAsync(null, request), created: true);

    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Update(long id, ProductRequest request) =>
        ToResult(await products.SaveAsync(id, request), created: false);

    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id:long}")]
    public async Task<IActionResult> Hide(long id) =>
        await products.HideAsync(id) ? NoContent() : NotFound(new { message = "Không tìm thấy sản phẩm" });

    private IActionResult ToResult((SaveStatus Status, long Id) result, bool created) => result.Status switch
    {
        SaveStatus.NotFound => NotFound(new { message = "Không tìm thấy sản phẩm" }),
        SaveStatus.DuplicateSlug => Conflict(new { message = "Slug đã tồn tại" }),
        SaveStatus.BadCategory => BadRequest(new { message = "Danh mục không tồn tại" }),
        _ => created ? StatusCode(201, new { id = result.Id }) : NoContent()
    };
}