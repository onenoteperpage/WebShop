using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using WebShop.Api.Data;
using WebShop.Api.Models;

var builder = WebApplication.CreateBuilder(args);

// Postgres via Npgsql
builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseNpgsql(builder.Configuration.GetConnectionString("db")));

// Controllers + JSON
builder.Services.AddControllers().AddJsonOptions(o =>
{
    o.JsonSerializerOptions.PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase;
});

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// CORS (adjust to your frontend origin)
var allowed = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "http://localhost:5173", "http://localhost:8080" };
builder.Services.AddCors(p => p.AddPolicy("frontend", policy =>
    policy.WithOrigins(allowed).AllowAnyHeader().AllowAnyMethod()));

// Simple IP rate limiting
builder.Services.AddRateLimiter(opt =>
{
    opt.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(ctx =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "anon",
            factory: _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 180,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            }));
});

var app = builder.Build();

// Migrate database on startup
// after app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<WebShop.Api.Data.AppDbContext>();
    db.Database.Migrate();

    // Seed categories if empty
    if (!await db.Categories.AnyAsync())
    {
        var categories = new[]
        {
            new Category { Name = "TestCat",   Slug = "testcat",   Active = true },
            new Category { Name = "Disposables", Slug = "disposables", Active = true },
            new Category { Name = "Pods",      Slug = "pods",      Active = true }
        };
        db.Categories.AddRange(categories);
        await db.SaveChangesAsync();
    }

    // Build a lookup for CategoryId
    var catBySlug = await db.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);

    // Seed products if empty
    if (!await db.Products.AnyAsync())
    {
        var now = DateTime.UtcNow;

        db.Products.AddRange(
            new Product
            {
                Sku = NanoidDotNet.Nanoid.Generate(),
                Name = "Sample Disposable A",
                CategoryId = catBySlug["disposables"],
                PriceCents = 2499,
                ImageUrl = null,
                Active = true,
                IsFeatured = true,
                SpecialPriceCents = 1999,
                SpecialStartsUtc = now.AddDays(-1),
                SpecialEndsUtc = now.AddDays(7)
            },
            new Product
            {
                Sku = NanoidDotNet.Nanoid.Generate(),
                Name = "Sample Pod Kit",
                CategoryId = catBySlug["pods"],
                PriceCents = 4999,
                ImageUrl = null,
                Active = true,
                IsFeatured = false
            },
            new Product
            {
                Sku = NanoidDotNet.Nanoid.Generate(),
                Name = "Test Product",
                CategoryId = catBySlug["testcat"],
                PriceCents = 999,
                ImageUrl = null,
                Active = true
            }
        );

        await db.SaveChangesAsync();
    }
}


app.UseRateLimiter();
app.UseCors("frontend");

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.MapControllers();

app.Run();
