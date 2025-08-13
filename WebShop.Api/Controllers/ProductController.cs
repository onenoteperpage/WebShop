using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Shop.Api.Data;
using Shop.Api.Dtos;

namespace Shop.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> Get()
        => Ok(await db.Products
            .Where(p => p.Active)
            .Select(p => new ProductDto(p.Id, p.Sku, p.Name, p.PriceCents, p.ImageUrl))
            .ToListAsync());
}
