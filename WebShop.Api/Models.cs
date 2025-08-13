namespace Shop.Api.Models;

public class Product
{
    public int Id { get; private set; }
    public string Sku { get; private set; }
    public string Name { get; private set; }
    public int PriceCents { get; private set; }
    public string? ImageUrl { get; private set; }
    public bool Active { get; private set; } = true;

    public Product(string sku, string name, int priceCents, string? imageUrl)
        => (Sku, Name, PriceCents, ImageUrl) = (sku, name, priceCents, imageUrl);
}

public enum OrderStatus { Pending, Paid, Failed, Refunded }

public class Order
{
    public int Id { get; set; }
    public string PublicId { get; set; } = Guid.NewGuid().ToString("N");
    public string Email { get; set; } = default!;
    public string? CustomerName { get; set; }
    public string? ShippingAddress { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public int SubtotalCents { get; set; }
    public int TotalCents { get; set; }
    public string Currency { get; set; } = "AUD";
    public string? StripeSessionId { get; set; }
    public DateTime CreatedUtc { get; set; } = DateTime.UtcNow;
    public List<OrderItem> Items { get; set; } = [];
}

public class OrderItem
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public Order? Order { get; set; }
    public int ProductId { get; set; }
    public string Sku { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int UnitPriceCents { get; set; }
    public int Quantity { get; set; }
}
