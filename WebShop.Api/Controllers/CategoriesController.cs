using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using WebShop.Api.Data;
using WebShop.Api.Dtos;
using WebShop.Api.Models;

namespace WebShop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController(AppDbContext db) : ControllerBase
{
    // shared projection from Product -> ProductDto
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
            (p.SpecialPriceCents != null)
                && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
                && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
                && (p.SpecialPriceCents < p.PriceCents),
            (p.SpecialPriceCents != null)
                && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
                && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
                && (p.SpecialPriceCents < p.PriceCents)
                ? p.SpecialPriceCents!.Value
                : p.PriceCents,
            ((p.SpecialPriceCents != null)
              && (p.SpecialStartsUtc == null || DateTime.UtcNow >= p.SpecialStartsUtc)
              && (p.SpecialEndsUtc == null || DateTime.UtcNow <= p.SpecialEndsUtc)
              && (p.SpecialPriceCents < p.PriceCents))
                ? (int?)Math.Round(((double)(p.PriceCents - p.SpecialPriceCents!.Value) * 100.0) / p.PriceCents)
                : null
        ));

    // GET: api/categories
    // -> list active categories with product counts
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CategoryDto>>> GetAll()
    {
        var rows = await db.Categories
            .AsNoTracking()
            .Where(c => c.Active)
            .OrderBy(c => c.Name)
            .Select(c => new CategoryDto(
                c.Id, c.Name, c.Slug, c.Active,
                c.Products.Count(p => p.Active)))
            .ToListAsync();

        return Ok(rows);
    }

    // GET: api/categories/{slug}
    [HttpGet("{slug}", Name = nameof(GetBySlug))]
    public async Task<ActionResult<CategoryDto>> GetBySlug(string slug)
    {
        var c = await db.Categories
            .AsNoTracking()
            .Include(x => x.Products)
            .FirstOrDefaultAsync(x => x.Slug == slug);

        if (c is null) return NotFound();

        return new CategoryDto(c.Id, c.Name, c.Slug, c.Active,
            c.Products.Count(p => p.Active));
    }

    // (Admin) POST: api/categories
    [HttpPost]
    public async Task<ActionResult<CategoryDto>> Create([FromBody] CreateCategoryDto dto)
    {
        var name = dto.Name.Trim();
        var slug = Slugify(name);

        // ensure unique slug
        var suffix = 1;
        var baseSlug = slug;
        while (await db.Categories.AnyAsync(x => x.Slug == slug))
            slug = $"{baseSlug}-{suffix++}";

        var c = new Category { Name = name, Slug = slug, Active = dto.Active };
        db.Categories.Add(c);
        await db.SaveChangesAsync();

        return CreatedAtRoute(nameof(GetBySlug), new { slug = c.Slug },
            new CategoryDto(c.Id, c.Name, c.Slug, c.Active, 0));
    }

    // (Admin) PUT: api/categories/{id}
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateCategoryDto dto)
    {
        var c = await db.Categories.FirstOrDefaultAsync(x => x.Id == id);
        if (c is null) return NotFound();

        var newName = dto.Name.Trim();
        if (!string.Equals(newName, c.Name, StringComparison.Ordinal))
        {
            c.Name = newName;
            c.Slug = Slugify(newName); // regenerate slug on rename (optional)
        }
        c.Active = dto.Active;

        await db.SaveChangesAsync();
        return NoContent();
    }

    // Products in category (slug)
    // GET: api/categories/{slug}/products
    [HttpGet("{slug}/products")]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetProductsInCategory(string slug)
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

    // simple slugifier; replace with your preferred lib if you like
    private static string Slugify(string s)
    {
        s = s.ToLowerInvariant().Trim();
        var chars = s.Select(ch => char.IsLetterOrDigit(ch) ? ch : '-').ToArray();
        var slug = new string(chars);
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }
}
