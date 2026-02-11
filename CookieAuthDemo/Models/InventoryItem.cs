namespace CookieAuthDemo.Models;

/// <summary>
/// Represents an item in the in-memory inventory store.
/// </summary>
public class InventoryItem
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Department { get; set; } = string.Empty;
    public int Quantity { get; set; }
}
