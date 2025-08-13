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

public record CreateProductDto(
    string Name,
    int CategoryId,
    int PriceCents,
    string? ImageUrl,
    bool Active = true,
    bool IsFeatured = false,
    int? SpecialPriceCents = null,
    DateTime? SpecialStartsUtc = null,
    DateTime? SpecialEndsUtc = null,
    int? SpecialPercent = null
);
public record UpdateProductDto(
    string Sku,
    string Name,
    int CategoryId,
    int PriceCents,
    string? ImageUrl,
    bool Active,
    bool IsFeatured,
    int? SpecialPriceCents,
    DateTime? SpecialStartsUtc,
    DateTime? SpecialEndsUtc,
    int? SpecialPercent
);

public record CategoryDto(int Id, string Name, string Slug, bool Active, int ProductCount);
public record CreateCategoryDto(string Name, bool Active = true);
public record UpdateCategoryDto(string Name, bool Active = true);