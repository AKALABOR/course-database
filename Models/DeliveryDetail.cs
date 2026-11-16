namespace WarehouseCourseApp.Models;

public class DeliveryDetail
{
    public int Id { get; set; }
    public int DeliveryId { get; set; }
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal PurchasePrice { get; set; }

    public virtual Delivery Delivery { get; set; } = null!;
    public virtual Product Product { get; set; } = null!;
}
