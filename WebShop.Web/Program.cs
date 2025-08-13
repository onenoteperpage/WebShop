using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Polly;
using WebShop.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Razor Components / Blazor Server
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();

// Read API base URL from config (or fallback)
var apiBase = builder.Configuration["Api:BaseUrl"] ?? "http://localhost:5164";

// Named HttpClient factory: "client"
builder.Services.AddHttpClient("ApiHttpClient", c =>
{
    c.BaseAddress = new Uri(apiBase);
})
.AddTransientHttpErrorPolicy(p =>
    p.WaitAndRetryAsync(3, attempt => TimeSpan.FromMilliseconds(200 * attempt)));

// Register API wrapper using the named client
builder.Services.AddScoped<ApiClient>(sp =>
{
    var factory = sp.GetRequiredService<IHttpClientFactory>();
    return new ApiClient(factory.CreateClient("ApiHttpClient"));
});

// Cart state (scoped per user connection)
builder.Services.AddScoped<CartState>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.MapBlazorHub();
app.MapFallbackToPage("/_Host");

app.Run();
