namespace LogiTrack.Web.Models;

public sealed class ShoppingCartSnapshot
{
    public int CartId { get; set; }
    public DateTime ExpiresAt { get; set; }
    public List<ShoppingCartLine> Items { get; set; } = new();
}

public sealed class ShoppingCartLine
{
    public int InventoryItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public int AvailableQuantity { get; set; }
    public string Location { get; set; } = string.Empty;
}
