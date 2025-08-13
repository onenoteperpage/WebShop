using System.Collections.ObjectModel;
using WebShop.Web.Data;

namespace WebShop.Web.Services;

public class CartState
{
    public class Line
    {
        public int ProductId { get; set; }
        public string Name { get; set; } = "";
        public int UnitPriceCents { get; set; }
        public int Qty { get; set; }
    }

    private readonly List<Line> _lines = new();
    public ReadOnlyCollection<Line> Lines => _lines.AsReadOnly();
    public int SubtotalCents => _lines.Sum(l => l.UnitPriceCents * l.Qty);
    public int Count => _lines.Sum(l => l.Qty);

    public event Action? OnChange;

    public void Add(ProductDto p, int qty = 1)
    {
        var existing = _lines.FirstOrDefault(x => x.ProductId == p.Id);
        if (existing is null) _lines.Add(new Line { ProductId = p.Id, Name = p.Name, UnitPriceCents = p.PriceCents, Qty = Math.Max(1, qty) });
        else existing.Qty += Math.Max(1, qty);
        OnChange?.Invoke();
    }

    public void SetQty(int productId, int qty)
    {
        var i = _lines.FindIndex(l => l.ProductId == productId);
        if (i < 0) return;
        if (qty <= 0) _lines.RemoveAt(i);
        else _lines[i].Qty = qty;
        OnChange?.Invoke();
    }

    public void Clear()
    {
        _lines.Clear();
        OnChange?.Invoke();
    }

    public List<CreateOrderDto.CartLine> ToOrderLines()
        => _lines.Select(l => new CreateOrderDto.CartLine(l.ProductId, l.Qty)).ToList();
}