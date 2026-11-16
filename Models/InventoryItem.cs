namespace WarehouseCourseApp.Models;

public class InventoryItem
{
    public int Id { get; set; }
    public int WarehouseId { get; set; }
    public int ProductId { get; set; }
    public int QuantityInStock { get; set; }
    public int MinStockLevel { get; set; }
    public DateTime LastUpdated { get; set; }

    public virtual Warehouse Warehouse { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
}
