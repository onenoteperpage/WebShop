using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe.Checkout;
using WebShop.Api.Data;
using WebShop.Api.Dtos;
using WebShop.Api.Models;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CheckoutController(AppDbContext db, IConfiguration cfg) : ControllerBase
{
    [HttpPost("create-session")]
    public async Task<IActionResult> CreateSession([FromBody] CreateCheckoutDto dto)
    {
        if (dto is null || dto.Lines is null || dto.Lines.Count == 0)
            return BadRequest("Cart empty.");

        var productMap = await db.Products
            .Where(p => dto.Lines.Select(l => l.ProductId).Contains(p.Id) && p.Active)
            .ToDictionaryAsync(p => p.Id);

        var items = dto.Lines.Select(l =>
        {
            var p = productMap[l.ProductId];
            return new { p, qty = Math.Max(1, l.Qty) };
        }).ToList();

        var subtotal = items.Sum(x => x.p.PriceCents * x.qty);

        var order = new Order
        {
            Email = dto.Email.Trim(),
            CustomerName = dto.Name,
            ShippingAddress = dto.Address,
            SubtotalCents = subtotal,
            TotalCents = subtotal, // add shipping/tax if needed
            Items = items.Select(x => new OrderItem
            {
                ProductId = x.p.Id,
                Sku = x.p.Sku,
                Name = x.p.Name,
                UnitPriceCents = x.p.PriceCents,
                Quantity = x.qty
            }).ToList()
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var domain = cfg["App:PublicBaseUrl"]!.TrimEnd('/');
        var successUrl = $"{domain}/success.html?oid={order.PublicId}";
        var cancelUrl  = $"{domain}/cancel.html?oid={order.PublicId}";

        var lineItems = order.Items.Select(i => new SessionLineItemOptions
        {
            Quantity = i.Quantity,
            PriceData = new SessionLineItemPriceDataOptions
            {
                UnitAmount = i.UnitPriceCents,
                Currency = order.Currency.ToLowerInvariant(),
                ProductData = new SessionLineItemPriceDataProductDataOptions { Name = i.Name }
            }
        }).ToList();

        var options = new SessionCreateOptions
        {
            Mode = "payment",
            CustomerEmail = order.Email,
            SuccessUrl = successUrl,
            CancelUrl = cancelUrl,
            LineItems = lineItems
        };

        var svc = new SessionService();
        var session = await svc.CreateAsync(options);

        order.StripeSessionId = session.Id;
        await db.SaveChangesAsync();

        return Ok(new { url = session.Url, oid = order.PublicId });
    }

    // email-based order lookup (for Track page)
    [HttpGet("orders-by-email")]
    public async Task<IActionResult> OrdersByEmail([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return BadRequest();
        var orders = await db.Orders
            .Where(o => o.Email == email.Trim())
            .OrderByDescending(o => o.CreatedUtc)
            .Select(o => new {
                o.PublicId, o.Status, o.TotalCents, o.Currency, o.CreatedUtc
            }).ToListAsync();
        return Ok(orders);
    }
}
