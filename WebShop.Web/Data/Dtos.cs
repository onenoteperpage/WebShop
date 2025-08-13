using static WebShop.Web.Data.CreateOrderDto;

namespace WebShop.Web.Data;

public record ProductDto(int Id, string Sku, string Name, int PriceCents, string? ImageUrl);
public record OrderListItem(string PublicId, string Status, int TotalCents, string Currency, DateTime CreatedUtc);

// Mirrors the API payload. The API may evolve to return a redirect URL; handle both cases client-side.
public record CreateOrderDto(string Email, string? Name, string? Address, List<CartLine> Lines)
{
    public record CartLine(int ProductId, int Qty);
}

public record CreateOrderResponse(string? Oid, int? TotalCents, string? Currency, string? Url);