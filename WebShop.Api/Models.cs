using System.ComponentModel.DataAnnotations.Schema;
namespace WebShop.Api.Models;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = default!;

    // FK + navigation
    public int CategoryId { get; set; }
    public Category Category { get; set; } = default!;

    public string Name { get; set; } = default!;
    public int PriceCents { get; set; }                  // base/original price
    public string? ImageUrl { get; set; }
    public bool Active { get; set; } = true;

    // ---- New: merchandising & promo ----
    public bool IsFeatured { get; set; }                 // show on "Featured" shelves

    // If set, this is the sale price (in cents). Use date window below to schedule.
    public int? SpecialPriceCents { get; set; }          // null = no special
    public DateTime? SpecialStartsUtc { get; set; }      // optional start time
    public DateTime? SpecialEndsUtc { get; set; }      // optional end time

    // Optional: if you prefer a percent discount for marketing display
    // (store as whole percent, e.g., 15 = 15%). Not used for price math if SpecialPriceCents is set.
    public int? SpecialPercent { get; set; }             // null = none, range 1..90 typical

    // ---- Computed (not mapped) helpers for API/UI convenience ----
    [NotMapped]
    public bool IsSpecialActive
    {
        get
        {
            if (SpecialPriceCents is null) return false;
            var now = DateTime.UtcNow;
            if (SpecialStartsUtc is not null && now < SpecialStartsUtc.Value) return false;
            if (SpecialEndsUtc is not null && now > SpecialEndsUtc.Value) return false;
            return SpecialPriceCents < PriceCents;
        }
    }

    /// <summary>Price the shopper should pay right now (cents).</summary>
    [NotMapped]
    public int EffectivePriceCents
        => IsSpecialActive ? SpecialPriceCents!.Value : PriceCents;

    /// <summary>Computed discount percent for display (e.g., “-20%”).</summary>
    [NotMapped]
    public int? EffectiveDiscountPercent
    {
        get
        {
            if (!IsSpecialActive) return null;
            var basePrice = PriceCents;
            var special = SpecialPriceCents!.Value;
            if (basePrice <= 0 || special >= basePrice) return null;
            var pct = (int)Math.Round((basePrice - special) * 100.0 / basePrice);
            return Math.Clamp(pct, 1, 95);
        }
    }

    public Product() { }

    public Product(string sku, int categoryId, string name, int priceCents, string? imageUrl, bool active = true)
    {
        Sku = sku;
        CategoryId = categoryId;
        Name = name;
        PriceCents = priceCents;
        ImageUrl = imageUrl;
        Active = active;
    }
}

public class Category
{
    public int Id { get; set; }

    // Slug is handy for URLs/filters, keep it unique
    public string Slug { get; set; } = default!;
    public string Name { get; set; } = default!;
    public bool Active { get; set; } = true;

    public List<Product> Products { get; set; } = [];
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
