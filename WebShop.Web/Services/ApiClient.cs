using System.Net.Http.Json;
using WebShop.Web.Data;

namespace WebShop.Web.Services;

public class ApiClient
{
    private readonly HttpClient _http;
    public ApiClient(HttpClient http) => _http = http;

    public async Task<List<ProductDto>> GetProductsAsync(CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<ProductDto>>("/api/products", cancellationToken: ct)
           ?? new List<ProductDto>();

    public async Task<CreateOrderResponse?> CreateOrderAsync(CreateOrderDto dto, CancellationToken ct = default)
    {
        var resp = await _http.PostAsJsonAsync("/api/orders", dto, cancellationToken: ct);
        if (!resp.IsSuccessStatusCode) return null;
        try { return await resp.Content.ReadFromJsonAsync<CreateOrderResponse>(cancellationToken: ct); }
        catch
        {
            var dyn = await resp.Content.ReadFromJsonAsync<Dictionary<string, object>>(cancellationToken: ct) ?? new();
            dyn.TryGetValue("oid", out var oid);
            dyn.TryGetValue("totalCents", out var total);
            dyn.TryGetValue("currency", out var curr);
            dyn.TryGetValue("url", out var url);
            int? totalCents = null;
            if (total is System.Text.Json.JsonElement je && je.TryGetInt32(out var iv)) totalCents = iv;
            return new CreateOrderResponse(oid?.ToString(), totalCents, curr?.ToString(), url?.ToString());
        }
    }

    public async Task<List<OrderListItem>> GetOrdersByEmailAsync(string email, CancellationToken ct = default)
        => await _http.GetFromJsonAsync<List<OrderListItem>>($"/api/orders/by-email?email={Uri.EscapeDataString(email)}", cancellationToken: ct)
           ?? new();
}