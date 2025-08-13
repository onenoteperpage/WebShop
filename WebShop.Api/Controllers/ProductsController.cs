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
    // maps Product -> ProductDto with computed fields
    private static IQueryable<ProductDto> ProjectToDto(IQueryable<Product> q) => q
        .Select(p => new ProductDto(
            p.Id,
            p.Sku,
            p.Name,
            p.PriceCents,
            p.ImageUrl,
            p.CategoryId,
            p.Category.Name,
            p.IsFeatured,
            // computed (NotMapped) members are OK to project directly if you prefer to re-compute here:
            // IsSpecialActive:
            (p.SpecialPriceCents != null)
                && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
                && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
                && (p.SpecialPriceCents < p.PriceCents),

            // EffectivePriceCents:
            (p.SpecialPriceCents != null)
                && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
                && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
                && (p.SpecialPriceCents < p.PriceCents)
                ? p.SpecialPriceCents!.Value
                : p.PriceCents,

            // EffectiveDiscountPercent:
            ((p.SpecialPriceCents != null)
              && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
              && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
              && (p.SpecialPriceCents < p.PriceCents))
                ? (int?)EF.Functions.NullableRound(((double)(p.PriceCents - p.SpecialPriceCents!) * 100.0) / p.PriceCents)
                : null
        ));

    // GET: api/products
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll()
        => Ok(await ProjectToDto(
                db.Products.AsNoTracking().Where(p => p.Active).OrderBy(p => p.Name))
            .ToListAsync());

    // GET: api/products/featured
    [HttpGet("featured")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetFeatured()
        => Ok(await ProjectToDto(
                db.Products.AsNoTracking().Where(p => p.Active && p.IsFeatured).OrderBy(p => p.Name))
            .ToListAsync());

    // GET: api/products/5
    [HttpGet("{id:int}", Name = nameof(GetById))]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var dto = await ProjectToDto(
            db.Products.AsNoTracking().Where(x => x.Id == id))
            .FirstOrDefaultAsync();

        return dto is null ? NotFound() : Ok(dto);
    }

    // POST: api/products
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create([FromBody] CreateProductDto dto)
    {
        if (!ModelState.IsValid) return ValidationProblem(ModelState);

        // Ensure category exists/active (optional but recommended)
        var catExists = await db.Categories.AnyAsync(c => c.Id == dto.CategoryId);
        if (!catExists) return BadRequest("Invalid category.");

        var sku = NanoidDotNet.Nanoid.Generate().Trim();

        // idempotent pre-check (SKU collision is unlikely, but keep pattern)
        var existing = await db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Sku == sku);
        if (existing is not null)
            return Ok(await ProjectToDto(db.Products.AsNoTracking().Where(p => p.Id == existing.Id)).FirstAsync());

        var p = new Product
        {
            Sku = sku,
            Name = dto.Name.Trim(),
            CategoryId = dto.CategoryId,
            PriceCents = dto.PriceCents,
            ImageUrl = dto.ImageUrl,
            Active = dto.Active,
            IsFeatured = dto.IsFeatured,
            SpecialPriceCents = dto.SpecialPriceCents,
            SpecialStartsUtc = dto.SpecialStartsUtc,
            SpecialEndsUtc = dto.SpecialEndsUtc,
            SpecialPercent = dto.SpecialPercent
        };

        try
        {
            db.Products.Add(p);
            await db.SaveChangesAsync();

            var created = await ProjectToDto(db.Products.AsNoTracking().Where(x => x.Id == p.Id)).FirstAsync();
            return CreatedAtRoute(nameof(GetById), new { id = p.Id }, created);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException pg && pg.SqlState == "23505")
        {
            existing = await db.Products.AsNoTracking().FirstOrDefaultAsync(x => x.Sku == sku);
            if (existing is not null)
                return Ok(await ProjectToDto(db.Products.AsNoTracking().Where(x => x.Id == existing.Id)).FirstAsync());
            throw;
        }
    }

    // PUT: api/products/5
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateProductDto dto)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        // validate category
        if (!await db.Categories.AnyAsync(c => c.Id == dto.CategoryId))
            return BadRequest("Invalid category.");

        p.Sku = dto.Sku.Trim();
        p.Name = dto.Name.Trim();
        p.CategoryId = dto.CategoryId;
        p.PriceCents = dto.PriceCents;
        p.ImageUrl = dto.ImageUrl;
        p.Active = dto.Active;
        p.IsFeatured = dto.IsFeatured;
        p.SpecialPriceCents = dto.SpecialPriceCents;
        p.SpecialStartsUtc = dto.SpecialStartsUtc;
        p.SpecialEndsUtc = dto.SpecialEndsUtc;
        p.SpecialPercent = dto.SpecialPercent;

        await db.SaveChangesAsync();
        return NoContent();
    }

    // PATCH: api/products/5/activate?active=true
    [HttpPatch("{id:int}/activate")]
    public async Task<IActionResult> SetActive(int id, [FromQuery] bool active = true)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        p.Active = active;
        await db.SaveChangesAsync();
        return NoContent();
    }

    // DELETE: api/products/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var p = await db.Products.FirstOrDefaultAsync(x => x.Id == id);
        if (p is null) return NotFound();

        db.Products.Remove(p);
        await db.SaveChangesAsync();
        return NoContent();
    }

    // GET: api/products/by-category/{slug}
    [HttpGet("by-category/{slug}")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetByCategorySlug(string slug)
    {
        var cat = await db.Categories.AsNoTracking().FirstOrDefaultAsync(c => c.Slug == slug && c.Active);
        if (cat is null) return NotFound();

        var items = await ProjectToDto(
                db.Products.AsNoTracking()
                  .Where(p => p.Active && p.CategoryId == cat.Id)
                  .OrderBy(p => p.Name))
            .ToListAsync();

        return Ok(items);
    }

    // GET: api/products/search?categoryId=123&categorySlug=disposables&featured=true
    [HttpGet("search")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> Search(
        [FromQuery] int? categoryId,
        [FromQuery] string? categorySlug,
        [FromQuery] bool? featured)
    {
        var q = db.Products.AsNoTracking().Where(p => p.Active);

        if (categoryId is not null)
            q = q.Where(p => p.CategoryId == categoryId);

        if (!string.IsNullOrWhiteSpace(categorySlug))
        {
            var cat = await db.Categories.AsNoTracking()
                .FirstOrDefaultAsync(c => c.Slug == categorySlug && c.Active);
            if (cat is null) return Ok(new List<ProductDto>());
            q = q.Where(p => p.CategoryId == cat.Id);
        }

        if (featured is true)
            q = q.Where(p => p.IsFeatured);

        var items = await ProjectToDto(q.OrderBy(p => p.Name)).ToListAsync();
        return Ok(items);
    }
}
