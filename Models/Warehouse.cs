namespace WarehouseCourseApp.Models;

public class Warehouse
{
    public int Id { get; set; }
    public string WarehouseName { get; set; } = null!;
    public string Location { get; set; } = null!;
    public int CapacityM3 { get; set; }
    public string ManagerName { get; set; } = null!;

    public virtual ICollection<Delivery> Deliveries { get; set; } = new List<Delivery>();
    public virtual ICollection<InventoryItem> InventoryItems { get; set; } = new List<InventoryItem>();
}
