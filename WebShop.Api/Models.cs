namespace WebShop.Api.Models;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = default!;
    public Category Category { get; set; } = default!;
    public string Name { get; set; } = default!;
    public int PriceCents { get; set; }
    public string? ImageUrl { get; set; }
    public bool Active { get; set; } = true;

    // EF needs a parameterless ctor
    public Product() { }

    // Convenience ctor (optional)
    public Product(string sku, Category category, string name, int priceCents, string? imageUrl, bool active = true)
    {
        Sku = sku;
        Category = category;
        Name = name;
        PriceCents = priceCents;
        ImageUrl = imageUrl;
        Active = active;
    }
}

public enum Category { TestCat, Alibarbar, HQD, BIMO, iGet, Fisco, Kuz, Groo, Relx, Pyro, Serein }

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
