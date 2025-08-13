using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using System.Threading.RateLimiting;
using WebShop.Api.Data;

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
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();
    if (!db.Products.Any())
    {
        db.Products.AddRange(
            new(NanoidDotNet.Nanoid.Generate(), WebShop.Api.Models.Category.TestCat, "Tee", 2500, "/img/tee.jpg"),
            new(NanoidDotNet.Nanoid.Generate(), WebShop.Api.Models.Category.TestCat, "Mug", 1800, "/img/mug.jpg"),
            new(NanoidDotNet.Nanoid.Generate(), WebShop.Api.Models.Category.TestCat, "Cap", 2200, "/img/cap.jpg")
        );
        db.SaveChanges();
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
