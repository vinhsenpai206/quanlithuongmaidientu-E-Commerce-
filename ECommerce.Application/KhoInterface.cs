using System.ComponentModel.DataAnnotations;

namespace ECommerce.Application;

public class VariantRequest
{
    [Required, StringLength(60)] public string Sku { get; set; } = "";
    [StringLength(20)] public string? Size { get; set; }
    [StringLength(40)] public string? Color { get; set; }
    [Range(0, 999999999)] public decimal Price { get; set; }
    [Range(0, 100000)] public int Quantity { get; set; }
}

public class StockRequest
{
    [Range(1, 100000)] public int Quantity { get; set; }
}

public interface IInventoryRepository
{
    // null: không có sản phẩm, -1: trùng SKU
    Task<long?> AddVariantAsync(long productId, VariantRequest request, long userId);
    Task<int?> ImportAsync(long variantId, int quantity, long userId);
}