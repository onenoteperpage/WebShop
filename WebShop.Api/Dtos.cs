using static WebShop.Api.Dtos.CreateCheckoutDto;

namespace WebShop.Api.Dtos;

public record ProductDto(
    int Id,
    string Sku,
    string Name,
    int PriceCents,
    string? ImageUrl,
    int CategoryId,
    string CategoryName,
    bool IsFeatured,
    bool IsSpecialActive,
    int EffectivePriceCents,
    int? EffectiveDiscountPercent
);


public record CreateCheckoutDto(
    string Email,
    string? Name,
    string? Address,
    List<CartLine> Lines
)
{
    public record CartLine(int ProductId, int Qty);
}

public record CreateOrderDto(
    string Email,
    string? Name,
    string? Address,
    List<CartLine> Lines
)
{
    public record CartLine(int ProductId, int Qty);
}

public record CreateProductDto(string Name, int PriceCents, string? ImageUrl, bool Active = true);
public record UpdateProductDto(string Sku, string Name, int PriceCents, string? ImageUrl, bool Active);
public record CategoryDto(int Id, string Name, string Slug, bool Active, int ProductCount);
public record CreateCategoryDto(string Name, bool Active = true);
public record UpdateCategoryDto(string Name, bool Active = true);