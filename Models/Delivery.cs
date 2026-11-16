namespace WarehouseCourseApp.Models;

public class Delivery
{
    public int Id { get; set; }
    public int SupplierId { get; set; }
    public int WarehouseId { get; set; }
    public DateTime DeliveryDate { get; set; }
    public string Status { get; set; } = null!;
    public decimal TotalAmount { get; set; }

    public virtual Supplier Supplier { get; set; } = null!;
    public virtual Warehouse Warehouse { get; set; } = null!;
    public virtual ICollection<DeliveryDetail> DeliveryDetails { get; set; } = new List<DeliveryDetail>();
}
