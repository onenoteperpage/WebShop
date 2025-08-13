using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebShop.Api.Data;
using WebShop.Api.Dtos;
using WebShop.Api.Models;

namespace WebShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class OrdersController(AppDbContext db) : ControllerBase
{
    // Create order (no payment). Returns public order id.
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateOrderDto dto)
    {
        if (dto is null || dto.Lines is null || dto.Lines.Count == 0)
            return BadRequest("Cart empty.");

        var ids = dto.Lines.Select(l => l.ProductId).ToArray();
        var products = await db.Products.Where(p => ids.Contains(p.Id) && p.Active).ToDictionaryAsync(p => p.Id);
        if (products.Count != ids.Distinct().Count()) return BadRequest("Invalid product(s).");

        var items = dto.Lines.Select(l => new { p = products[l.ProductId], qty = Math.Max(1, l.Qty) }).ToList();
        var subtotal = items.Sum(x => x.p.PriceCents * x.qty);

        var order = new Order
        {
            Email = dto.Email.Trim(),
            CustomerName = dto.Name,
            ShippingAddress = dto.Address,
            SubtotalCents = subtotal,
            TotalCents = subtotal,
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

        return Ok(new { oid = order.PublicId, totalCents = order.TotalCents, currency = order.Currency });
    }

    // Query orders by email
    [HttpGet("by-email")]
    public async Task<IActionResult> ByEmail([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email)) return BadRequest();
        var rows = await db.Orders
            .Where(o => o.Email == email.Trim())
            .OrderByDescending(o => o.CreatedUtc)
            .Select(o => new { o.PublicId, o.Status, o.TotalCents, o.Currency, o.CreatedUtc })
            .ToListAsync();
        return Ok(rows);
    }
}
