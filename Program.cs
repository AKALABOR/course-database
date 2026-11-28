using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using WarehouseCourseApp.Data;
using WarehouseCourseApp.Models;

namespace WarehouseCourseApp;

public class Program
{
    private const string DefaultSqlServerConn =
        "Server=localhost;Database=WarehouseDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=3;";

    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        bool forceInMemory = args.Contains("--in-memory") || args.Contains("--mock");
        bool useSqlServer = false;

        if (!forceInMemory)
        {
            try
            {
                var testOptions = new DbContextOptionsBuilder<WarehouseContext>()
                    .UseSqlServer(DefaultSqlServerConn)
                    .Options;
                using var testCtx = new WarehouseContext(testOptions);
                if (testCtx.Database.CanConnect())
                {
                    useSqlServer = true;
                }
            }
            catch
            {
                useSqlServer = false;
            }
        }

        if (useSqlServer)
        {
            builder.Services.AddDbContext<WarehouseContext>(opt => opt.UseSqlServer(DefaultSqlServerConn));
        }
        else
        {
            builder.Services.AddDbContext<WarehouseContext>(opt => opt.UseInMemoryDatabase("WarehouseCourseInMemoryDB"));
        }

        builder.Services.ConfigureHttpJsonOptions(opt =>
        {
            opt.SerializerOptions.ReferenceHandler = System.Text.Json.Serialization.ReferenceHandler.IgnoreCycles;
        });

        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
            {
                Title = "Warehouse Management Course API",
                Version = "v1",
                Description = "REST API для управління складським комплексом (Хомік Ф. А., ТЦР-31)"
            });
        });

        var app = builder.Build();

        // Seed initial data
        using (var scope = app.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<WarehouseContext>();
            WarehouseDbInitializer.Seed(db);
        }

        app.UseDefaultFiles();
        app.UseStaticFiles();

        app.UseSwagger();
        app.UseSwaggerUI(c =>
        {
            c.SwaggerEndpoint("/swagger/v1/swagger.json", "Warehouse Management API v1");
            c.RoutePrefix = "swagger";
        });

        // 1. PRODUCTS CRUD
        app.MapGet("/api/products", async (WarehouseContext db) =>
            await db.Products.Include(p => p.Category).OrderBy(p => p.Id).ToListAsync()
        ).WithTags("Products CRUD");

        app.MapPost("/api/products", async (Product p, WarehouseContext db) =>
        {
            if (p.Id <= 0)
            {
                int maxId = await db.Products.AnyAsync() ? await db.Products.MaxAsync(x => x.Id) : 0;
                p.Id = maxId + 1;
            }
            db.Products.Add(p);
            await db.SaveChangesAsync();
            return Results.Created($"/api/products/{p.Id}", p);
        }).WithTags("Products CRUD");

        app.MapPut("/api/products/{id:int}", async (int id, Product p, WarehouseContext db) =>
        {
            var existing = await db.Products.FindAsync(id);
            if (existing == null) return Results.NotFound();

            existing.ProductName = p.ProductName;
            existing.Sku = p.Sku;
            existing.UnitPrice = p.UnitPrice;
            existing.Unit = p.Unit;
            if (p.CategoryId > 0) existing.CategoryId = p.CategoryId;

            await db.SaveChangesAsync();
            return Results.Ok(existing);
        }).WithTags("Products CRUD");

        app.MapDelete("/api/products/{id:int}", async (int id, WarehouseContext db) =>
        {
            var p = await db.Products.FindAsync(id);
            if (p == null) return Results.NotFound();

            db.Products.Remove(p);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = $"Товар {id} видалено" });
        }).WithTags("Products CRUD");

        // 2. DELIVERIES CRUD
        app.MapGet("/api/deliveries", async (WarehouseContext db) =>
            await db.Deliveries
                .Include(d => d.Supplier)
                .Include(d => d.Warehouse)
                .OrderByDescending(d => d.DeliveryDate)
                .ToListAsync()
        ).WithTags("Deliveries CRUD");

        app.MapPost("/api/deliveries", async (Delivery d, WarehouseContext db) =>
        {
            if (d.Id <= 0)
            {
                int maxId = await db.Deliveries.AnyAsync() ? await db.Deliveries.MaxAsync(x => x.Id) : 0;
                d.Id = maxId + 1;
            }
            if (d.DeliveryDate == default) d.DeliveryDate = DateTime.Now;
            db.Deliveries.Add(d);
            await db.SaveChangesAsync();
            return Results.Created($"/api/deliveries/{d.Id}", d);
        }).WithTags("Deliveries CRUD");

        app.MapPatch("/api/deliveries/{id:int}/status", async (int id, string newStatus, WarehouseContext db) =>
        {
            var d = await db.Deliveries.FindAsync(id);
            if (d == null) return Results.NotFound();
            d.Status = newStatus;
            await db.SaveChangesAsync();
            return Results.Ok(d);
        }).WithTags("Deliveries CRUD");

        app.MapDelete("/api/deliveries/{id:int}", async (int id, WarehouseContext db) =>
        {
            var d = await db.Deliveries.FindAsync(id);
            if (d == null) return Results.NotFound();
            db.Deliveries.Remove(d);
            await db.SaveChangesAsync();
            return Results.Ok(new { message = $"Поставку {id} видалено" });
        }).WithTags("Deliveries CRUD");

        // 3. CATEGORIES CRUD
        app.MapGet("/api/categories", async (WarehouseContext db) =>
            await db.Categories.OrderBy(c => c.Id).ToListAsync()
        ).WithTags("Categories CRUD");

        app.MapPost("/api/categories", async (Category c, WarehouseContext db) =>
        {
            if (c.Id <= 0)
            {
                int maxId = await db.Categories.AnyAsync() ? await db.Categories.MaxAsync(x => x.Id) : 0;
                c.Id = maxId + 1;
            }
            db.Categories.Add(c);
            await db.SaveChangesAsync();
            return Results.Created($"/api/categories/{c.Id}", c);
        }).WithTags("Categories CRUD");

        app.MapDelete("/api/categories/{id:int}", async (int id, WarehouseContext db) =>
        {
            var c = await db.Categories.FindAsync(id);
            if (c == null) return Results.NotFound();
            db.Categories.Remove(c);
            await db.SaveChangesAsync();
            return Results.Ok();
        }).WithTags("Categories CRUD");

        // 4. SUPPLIERS CRUD
        app.MapGet("/api/suppliers", async (WarehouseContext db) =>
            await db.Suppliers.OrderBy(s => s.Id).ToListAsync()
        ).WithTags("Suppliers CRUD");

        app.MapPost("/api/suppliers", async (Supplier s, WarehouseContext db) =>
        {
            if (s.Id <= 0)
            {
                int maxId = await db.Suppliers.AnyAsync() ? await db.Suppliers.MaxAsync(x => x.Id) : 0;
                s.Id = maxId + 1;
            }
            db.Suppliers.Add(s);
            await db.SaveChangesAsync();
            return Results.Created($"/api/suppliers/{s.Id}", s);
        }).WithTags("Suppliers CRUD");

        app.MapDelete("/api/suppliers/{id:int}", async (int id, WarehouseContext db) =>
        {
            var s = await db.Suppliers.FindAsync(id);
            if (s == null) return Results.NotFound();
            db.Suppliers.Remove(s);
            await db.SaveChangesAsync();
            return Results.Ok();
        }).WithTags("Suppliers CRUD");

        // 5. WAREHOUSES CRUD
        app.MapGet("/api/warehouses", async (WarehouseContext db) =>
            await db.Warehouses.OrderBy(w => w.Id).ToListAsync()
        ).WithTags("Warehouses CRUD");

        app.MapPost("/api/warehouses", async (Warehouse w, WarehouseContext db) =>
        {
            if (w.Id <= 0)
            {
                int maxId = await db.Warehouses.AnyAsync() ? await db.Warehouses.MaxAsync(x => x.Id) : 0;
                w.Id = maxId + 1;
            }
            db.Warehouses.Add(w);
            await db.SaveChangesAsync();
            return Results.Created($"/api/warehouses/{w.Id}", w);
        }).WithTags("Warehouses CRUD");

        app.MapDelete("/api/warehouses/{id:int}", async (int id, WarehouseContext db) =>
        {
            var w = await db.Warehouses.FindAsync(id);
            if (w == null) return Results.NotFound();
            db.Warehouses.Remove(w);
            await db.SaveChangesAsync();
            return Results.Ok();
        }).WithTags("Warehouses CRUD");

        // 6. REPORTS
        // Query 1: GroupBy, Sum, Count, Average
        app.MapGet("/api/reports/query1", async (WarehouseContext db) =>
        {
            var res = await db.Products
                .Include(p => p.Category)
                .Include(p => p.InventoryItems)
                .GroupBy(p => p.Category.CategoryName)
                .Select(g => new
                {
                    CategoryName = g.Key,
                    ProductsCount = g.Count(),
                    TotalUnits = g.SelectMany(p => p.InventoryItems).Sum(i => (int?)i.QuantityInStock) ?? 0,
                    AvgPrice = g.Average(p => p.UnitPrice),
                    TotalStockValue = g.SelectMany(p => p.InventoryItems).Sum(i => (decimal?)(i.QuantityInStock * i.Product.UnitPrice)) ?? 0m
                })
                .OrderByDescending(r => r.TotalStockValue)
                .ToListAsync();
            return Results.Ok(res);
        }).WithTags("Analytical Reports");

        // Query 2: Deficit
        app.MapGet("/api/reports/query2", async (WarehouseContext db) =>
        {
            var res = await db.Inventory
                .Include(i => i.Product)
                .Include(i => i.Warehouse)
                .Where(i => i.QuantityInStock <= i.MinStockLevel)
                .Select(i => new
                {
                    Sku = i.Product.Sku,
                    ProductName = i.Product.ProductName,
                    WarehouseName = i.Warehouse.WarehouseName,
                    CurrentStock = i.QuantityInStock,
                    MinStock = i.MinStockLevel,
                    Deficit = i.MinStockLevel - i.QuantityInStock
                })
                .OrderByDescending(r => r.Deficit)
                .ToListAsync();
            return Results.Ok(res);
        }).WithTags("Analytical Reports");

        // Query 3: Multi-Join Supplier deliveries
        app.MapGet("/api/reports/query3", async (WarehouseContext db) =>
        {
            var res = await db.Suppliers
                .Include(s => s.Deliveries)
                .Select(s => new
                {
                    SupplierName = s.CompanyName,
                    Contact = s.ContactPerson,
                    DeliveriesCount = s.Deliveries.Count(),
                    TotalAmount = s.Deliveries.Sum(d => (decimal?)d.TotalAmount) ?? 0m,
                    FirstDelivery = s.Deliveries.OrderBy(d => d.DeliveryDate).Select(d => (DateTime?)d.DeliveryDate).FirstOrDefault() ?? DateTime.Now,
                    LastDelivery = s.Deliveries.OrderByDescending(d => d.DeliveryDate).Select(d => (DateTime?)d.DeliveryDate).FirstOrDefault() ?? DateTime.Now
                })
                .OrderByDescending(r => r.TotalAmount)
                .ToListAsync();
            return Results.Ok(res);
        }).WithTags("Analytical Reports");

        // Query 4: Inventory Matrix
        app.MapGet("/api/reports/query4", async (WarehouseContext db) =>
        {
            var res = await db.Inventory
                .Include(i => i.Warehouse)
                .Include(i => i.Product)
                .ThenInclude(p => p.Category)
                .Select(i => new
                {
                    WarehouseName = i.Warehouse.WarehouseName,
                    ProductName = i.Product.ProductName,
                    Sku = i.Product.Sku,
                    CategoryName = i.Product.Category.CategoryName,
                    Quantity = i.QuantityInStock,
                    Unit = i.Product.Unit
                })
                .OrderBy(r => r.WarehouseName)
                .ThenBy(r => r.ProductName)
                .ToListAsync();
            return Results.Ok(res);
        }).WithTags("Analytical Reports");

        // Query 5: Advanced filtering
        app.MapGet("/api/reports/query5", async (string? status, WarehouseContext db) =>
        {
            var query = db.Deliveries
                .Include(d => d.Supplier)
                .Include(d => d.Warehouse)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status) && status != "Всі")
            {
                query = query.Where(d => d.Status == status);
            }

            var res = await query
                .OrderByDescending(d => d.DeliveryDate)
                .Select(d => new
                {
                    Id = d.Id,
                    DeliveryDate = d.DeliveryDate,
                    SupplierName = d.Supplier.CompanyName,
                    WarehouseName = d.Warehouse.WarehouseName,
                    Status = d.Status,
                    TotalAmount = d.TotalAmount
                })
                .ToListAsync();
            return Results.Ok(res);
        }).WithTags("Analytical Reports");

        var url = "http://localhost:5000";

        _ = Task.Run(async () =>
        {
            await Task.Delay(1000);
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
            }
            catch { }
        });

        app.Run(url);
    }
}
