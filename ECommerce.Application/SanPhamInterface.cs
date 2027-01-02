using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application;

public class ProductSummary
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public decimal? MinPrice { get; set; }
}

public class ProductVariant
{
    public long Id { get; set; }
    public string Sku { get; set; } = "";
    public string? Size { get; set; }
    public string? Color { get; set; }
    public decimal Price { get; set; }
    public int Available { get; set; }
}

public class ProductDetail
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string CategoryName { get; set; } = "";
    public string? Description { get; set; }
    public List<ProductVariant> Variants { get; set; } = [];
}

public class PagedResult
{
    public IEnumerable<ProductSummary> Items { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int Total { get; set; }
}

public class ProductRequest
{
    [Range(1, long.MaxValue)]
    public long CategoryId { get; set; }
    [Required, StringLength(255)]
    public string Name { get; set; } = "";
    [Required, StringLength(280), RegularExpression("^[a-z0-9-]+$")]
    public string Slug { get; set; } = "";
    public string? Description { get; set; }
}

public enum SaveStatus { Ok, NotFound, DuplicateSlug, BadCategory }

public interface IProductRepository
{
    Task<PagedResult> GetAllAsync(string? search, long? categoryId, decimal? minPrice, decimal? maxPrice, int page, int pageSize);
    Task<ProductDetail?> GetByIdAsync(long id);
    Task<(SaveStatus Status, long Id)> SaveAsync(long? id, ProductRequest request);
    Task<bool> HideAsync(long id);
}