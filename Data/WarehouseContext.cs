using Microsoft.EntityFrameworkCore;
using WarehouseCourseApp.Models;

namespace WarehouseCourseApp.Data;

public class WarehouseContext : DbContext
{
    public WarehouseContext()
    {
    }

    public WarehouseContext(DbContextOptions<WarehouseContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Category> Categories { get; set; } = null!;
    public virtual DbSet<Supplier> Suppliers { get; set; } = null!;
    public virtual DbSet<Warehouse> Warehouses { get; set; } = null!;
    public virtual DbSet<Product> Products { get; set; } = null!;
    public virtual DbSet<Delivery> Deliveries { get; set; } = null!;
    public virtual DbSet<DeliveryDetail> DeliveryDetails { get; set; } = null!;
    public virtual DbSet<InventoryItem> Inventory { get; set; } = null!;

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlServer("Server=localhost;Database=WarehouseDB;Trusted_Connection=True;TrustServerCertificate=True;");
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Category>(entity =>
        {
            entity.ToTable("Categories");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CategoryName).HasMaxLength(50).IsRequired();
            entity.HasIndex(e => e.CategoryName).IsUnique();
            entity.Property(e => e.Description).HasMaxLength(255);
        });

        modelBuilder.Entity<Supplier>(entity =>
        {
            entity.ToTable("Suppliers");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.CompanyName).HasMaxLength(100).IsRequired();
            entity.HasIndex(e => e.CompanyName).IsUnique();
            entity.Property(e => e.ContactPerson).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Phone).HasMaxLength(20).IsRequired();
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.Address).HasMaxLength(150).IsRequired();
        });

        modelBuilder.Entity<Warehouse>(entity =>
        {
            entity.ToTable("Warehouses");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.WarehouseName).HasMaxLength(50).IsRequired();
            entity.HasIndex(e => e.WarehouseName).IsUnique();
            entity.Property(e => e.Location).HasMaxLength(150).IsRequired();
            entity.Property(e => e.CapacityM3).IsRequired();
            entity.Property(e => e.ManagerName).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<Product>(entity =>
        {
            entity.ToTable("Products");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Sku).HasMaxLength(30).IsRequired();
            entity.HasIndex(e => e.Sku).IsUnique();
            entity.Property(e => e.ProductName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Unit).HasMaxLength(20).IsRequired();
            entity.Property(e => e.UnitPrice).HasColumnType("decimal(10,2)").IsRequired();

            entity.HasOne(d => d.Category)
                .WithMany(p => p.Products)
                .HasForeignKey(d => d.CategoryId);
        });

        modelBuilder.Entity<Delivery>(entity =>
        {
            entity.ToTable("Deliveries");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DeliveryDate).IsRequired();
            entity.Property(e => e.Status).HasMaxLength(20).IsRequired();
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(12,2)").HasDefaultValue(0m);

            entity.HasOne(d => d.Supplier)
                .WithMany(p => p.Deliveries)
                .HasForeignKey(d => d.SupplierId);

            entity.HasOne(d => d.Warehouse)
                .WithMany(p => p.Deliveries)
                .HasForeignKey(d => d.WarehouseId);
        });

        modelBuilder.Entity<DeliveryDetail>(entity =>
        {
            entity.ToTable("DeliveryDetails");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Quantity).IsRequired();
            entity.Property(e => e.PurchasePrice).HasColumnType("decimal(10,2)").IsRequired();
            entity.HasIndex(e => new { e.DeliveryId, e.ProductId }).IsUnique();

            entity.HasOne(d => d.Delivery)
                .WithMany(p => p.DeliveryDetails)
                .HasForeignKey(d => d.DeliveryId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Product)
                .WithMany(p => p.DeliveryDetails)
                .HasForeignKey(d => d.ProductId);
        });

        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.ToTable("Inventory");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.QuantityInStock).IsRequired();
            entity.Property(e => e.MinStockLevel).IsRequired();
            entity.Property(e => e.LastUpdated).IsRequired();
            entity.HasIndex(e => new { e.WarehouseId, e.ProductId }).IsUnique();

            entity.HasOne(d => d.Warehouse)
                .WithMany(p => p.InventoryItems)
                .HasForeignKey(d => d.WarehouseId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.Product)
                .WithMany(p => p.InventoryItems)
                .HasForeignKey(d => d.ProductId);
        });
    }
}
