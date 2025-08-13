namespace Shop.Api.Dtos;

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