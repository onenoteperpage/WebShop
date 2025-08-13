using static WebShop.Api.Dtos.CreateCheckoutDto;

namespace WebShop.Api.Dtos;

public record ProductDto(int Id, string Sku, string Name, int PriceCents, string? ImageUrl);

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