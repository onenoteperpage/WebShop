using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebShop.Api.Data;
using WebShop.Api.Dtos;
using WebShop.Api.Models;

namespace WebShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    // GET: api/Products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll()
        => Ok(await db.Products
            .Where(p => p.Active)
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto(p.Id, p.Sku, p.Name, p.PriceCents, p.ImageUrl))
            .ToListAsync());

    // GET: api/Products/5
    [HttpGet("{id:int}", Name = nameof(GetById))]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var p = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();
        return new ProductDto(p.Id, p.Sku, p.Name, p.PriceCents, p.ImageUrl);
    }

    // POST: api/Products
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        var sku = NanoidDotNet.Nanoid.Generate().Trim();

        // 1) Idempotent pre-check
        var existing = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Sku == sku);

        if (existing is not null)
        {
            // "Fail silently": no error, just return the existing product
            return Ok(new ProductDto(existing.Id, existing.Sku, existing.Name, existing.PriceCents, existing.ImageUrl));
        }

        var p = new Product
        {
            Sku = sku,
            Name = dto.Name.Trim(),
            PriceCents = dto.PriceCents,
            ImageUrl = dto.ImageUrl,
            Active = dto.Active
        };

        try
        {
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return CreatedAtRoute(nameof(GetById), new { id = p.Id },
                new ProductDto(p.Id, p.Sku, p.Name, p.PriceCents, p.ImageUrl));
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
        {
            // 2) Race-safety: unique violation hit anyway — return existing
            existing = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Sku == sku);
            if (existing is not null)
                return Ok(new ProductDto(existing.Id, existing.Sku, existing.Name, existing.PriceCents, existing.ImageUrl));

            // If somehow not found, bubble up
            throw;
        }
    }

    // PUT: api/Products/5 (full update)
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        p.Sku = dto.Sku.Trim();
        p.Name = dto.Name.Trim();
        p.PriceCents = dto.PriceCents;
        p.ImageUrl = dto.ImageUrl;
        p.Active = dto.Active;

        await db.SaveChangesAsync();
        return NoContent();
    }

    // PATCH: api/Products/5/activate?active=true
    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool active = true)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        p.Active = active;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: api/Products/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        db.Products.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }
}
