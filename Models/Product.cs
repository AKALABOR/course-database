namespace WarehouseCourseApp.Models;

public class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = null!;
    public string ProductName { get; set; } = null!;
    public int CategoryId { get; set; }
    public string Unit { get; set; } = null!;
    public decimal UnitPrice { get; set; }

    public virtual Category Category { get; set; } = null!;
    public virtual ICollection<DeliveryDetail> DeliveryDetails { get; set; } = new List<DeliveryDetail>();
    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
}
