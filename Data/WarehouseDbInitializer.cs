using System.Text.Json;
using WarehouseCourseApp.Models;

namespace WarehouseCourseApp.Data;

public static class WarehouseDbInitializer
{
    public class SeedContainer
    {
        public List<Category> Categories { get; set; } = new();
        public List<Supplier> Suppliers { get; set; } = new();
        public List<Warehouse> Warehouses { get; set; } = new();
        public List<Product> Products { get; set; } = new();
        public List<Delivery> Deliveries { get; set; } = new();
        public List<DeliveryDetail> DeliveryDetails { get; set; } = new();
        public List<InventoryItem> Inventory { get; set; } = new();
    }

    public static void Seed(WarehouseContext context)
    {
        if (context.Categories.Any())
        {
            return;
        }

        string jsonPath = FindSeedJson();
        if (!File.Exists(jsonPath))
        {
            Console.WriteLine($"[ПОПЕРЕДЖЕННЯ] Файл тестових даних не знайдено: {jsonPath}");
            return;
        }

        string json = File.ReadAllText(jsonPath);
        var data = JsonSerializer.Deserialize<SeedContainer>(json);
        if (data == null) return;

        context.Categories.AddRange(data.Categories);
        context.Suppliers.AddRange(data.Suppliers);
        context.Warehouses.AddRange(data.Warehouses);
        context.Products.AddRange(data.Products);
        context.Deliveries.AddRange(data.Deliveries);
        context.DeliveryDetails.AddRange(data.DeliveryDetails);
        context.Inventory.AddRange(data.Inventory);

        context.SaveChanges();
    }

    private static string FindSeedJson()
    {
        string[] candidates =
        {
            Path.Combine(AppContext.BaseDirectory, "Data", "warehouse_seed.json"),
            Path.Combine(AppContext.BaseDirectory, "warehouse_seed.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "Data", "warehouse_seed.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "warehouse_seed.json"),
            @"d:\Универ\ТПАБ\WarehouseCourseApp\Data\warehouse_seed.json"
        };

        foreach (var p in candidates)
        {
            if (File.Exists(p)) return p;
        }

        return candidates[0];
    }
}
