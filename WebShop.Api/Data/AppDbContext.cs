using Microsoft.EntityFrameworkCore;
using WebShop.Api.Models;

namespace WebShop.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Product> Products => Set<Product>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderItem> OrderItems => Set<OrderItem>();

    protected override void OnModelCreating(ModelBuilder m)
    {
        // Product
        m.Entity<Product>()
            .HasIndex(p => p.Sku)
            .IsUnique();

        m.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict); // keep products if a category is removed intentionally

            // Optional: speed up “featured” shelves (Postgres will create a partial index)
        m.Entity<Product>()
            .HasIndex(p => new { p.IsFeatured, p.Active });

    // Optional: guard rails
        m.Entity<Product>()
            .Property(p => p.PriceCents)
            .HasCheckConstraint("CK_Product_PriceCents_Positive", "\"PriceCents\" > 0");

        m.Entity<Product>()
            .Property(p => p.SpecialPercent)
            .HasCheckConstraint("CK_Product_SpecialPercent_Range", "\"SpecialPercent\" IS NULL OR (\"SpecialPercent\" BETWEEN 1 AND 95)");


        // Category
        m.Entity<Category>()
            .HasIndex(c => c.Slug)
            .IsUnique();

        m.Entity<Category>()
            .Property(c => c.Name)
            .HasMaxLength(80)
            .IsRequired();

        // Orders → OrderItems (unchanged)
        m.Entity<Order>()
            .HasMany(o => o.Items)
            .WithOne(i => i.Order!)
            .HasForeignKey(i => i.OrderId);
    }
}
