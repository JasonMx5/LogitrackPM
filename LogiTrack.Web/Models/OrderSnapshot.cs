namespace LogiTrack.Web.Models;

public sealed class OrderSnapshot
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ShippingAddress { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime DatePlaced { get; set; }
    public List<OrderLineSnapshot> Items { get; set; } = new();
}

public sealed class OrderLineSnapshot
{
    public int OrderItemId { get; set; }
    public int InventoryItemId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Location { get; set; } = string.Empty;
}
