using Microsoft.EntityFrameworkCore;
using WarehouseCourseApp.Data;
using WarehouseCourseApp.Models;

namespace WarehouseCourseApp;

public class Program
{
    private const string DefaultSqlServerConn =
        "Server=localhost;Database=WarehouseDB;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=3;";

    public static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;

        Console.WriteLine("================================================================================");
        Console.WriteLine("  КУРСОВА РОБОТА З ДИСЦИПЛІНИ ТПАБ                                              ");
        Console.WriteLine("  Тема: Автоматизована інформаційна система управління складським комплексом   ");
        Console.WriteLine("  Виконав: студент групи ТЦР-31б Хомік Федор Антонович, Варіант 24 («Склад»)    ");
        Console.WriteLine("  Технологія: C# .NET 10, Entity Framework Core 10.0.5, SQL Server / InMemory   ");
        Console.WriteLine("================================================================================");

        using var context = CreateDbContext(args);

        bool autoMode = args.Contains("--all") || args.Contains("--demo") || args.Contains("-a");
        if (autoMode)
        {
            RunAllTasks(context);
            return;
        }

        while (true)
        {
            Console.WriteLine("\n--- ГОЛОВНЕ МЕНЮ КУРСОВОГО ПРОЕКТУ ---");
            Console.WriteLine("1. Запит 1: Балансова вартість та кількість товарів за категоріями (GroupBy, Sum)");
            Console.WriteLine("2. Запит 2: Контроль критичних залишків товарів (Дефіцит на складах)");
            Console.WriteLine("3. Запит 3: Комплексна статистика поставок за контрагентами (Multi-Join)");
            Console.WriteLine("4. Запит 4: Зведена таблиця розподілу складських запасів (Pivot Matrix)");
            Console.WriteLine("5. Запит 5: Розширений пошук поставок за датами та статусом");
            Console.WriteLine("6. Демонстрація CRUD для 5 сутностей (Категорії, Постачальники, Склади, Товари, Поставки)");
            Console.WriteLine("7. Виконати повний демонстраційний прогін (усі звіти та операції)");
            Console.WriteLine("0. Вихід");
            Console.Write("Ваш вибір: ");

            string? choice = Console.ReadLine()?.Trim();
            if (choice == "0") break;

            switch (choice)
            {
                case "1": ExecuteQuery1(context); break;
                case "2": ExecuteQuery2(context); break;
                case "3": ExecuteQuery3(context); break;
                case "4": ExecuteQuery4(context); break;
                case "5": ExecuteQuery5(context); break;
                case "6": DemoCrudOperations(context); break;
                case "7": RunAllTasks(context); break;
                default: Console.WriteLine("Невірний пункт меню."); break;
            }
        }
    }

    private static WarehouseContext CreateDbContext(string[] args)
    {
        bool forceInMemory = args.Contains("--in-memory") || args.Contains("--mock");

        if (!forceInMemory)
        {
            try
            {
                var sqlBuilder = new DbContextOptionsBuilder<WarehouseContext>();
                sqlBuilder.UseSqlServer(DefaultSqlServerConn);
                var testCtx = new WarehouseContext(sqlBuilder.Options);

                if (testCtx.Database.CanConnect())
                {
                    Console.WriteLine("[INFO] Успішно підключено до Microsoft SQL Server (база даних WarehouseDB).");
                    WarehouseDbInitializer.Seed(testCtx);
                    return testCtx;
                }
            }
            catch
            {
                // Fallback to in-memory provider
            }
        }

        Console.WriteLine("[INFO] Служба SQL Server недоступна локально або активовано тестовий демонстраційний режим.");
        Console.WriteLine("[INFO] Ініціалізація автономного провайдера EF Core InMemory з еталонним набором даних Складу.");

        var memBuilder = new DbContextOptionsBuilder<WarehouseContext>();
        memBuilder.UseInMemoryDatabase("WarehouseCourseDemoDb");
        var memCtx = new WarehouseContext(memBuilder.Options);
        WarehouseDbInitializer.Seed(memCtx);
        return memCtx;
    }

    public static void RunAllTasks(WarehouseContext context)
    {
        ExecuteQuery1(context);
        ExecuteQuery2(context);
        ExecuteQuery3(context);
        ExecuteQuery4(context);
        ExecuteQuery5(context);
        DemoCrudOperations(context);
    }

    // ==========================================
    // 5 СКЛАДНИХ АНАЛІТИЧНИХ ЗАПИТІВ (LINQ)
    // ==========================================

    public static void ExecuteQuery1(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ЗАПИТ 1: Кількість найменувань та балансова вартість за категоріями           ");
        Console.WriteLine("  (LINQ GroupBy, Sum, Count, Average)                                           ");
        Console.WriteLine("================================================================================");

        var query = context.Categories
            .Select(c => new
            {
                Category = c.CategoryName,
                ProductCount = c.Products.Count(),
                TotalStockUnits = c.Products.SelectMany(p => p.InventoryItems).Sum(i => (int?)i.QuantityInStock) ?? 0,
                TotalValue = c.Products.SelectMany(p => p.InventoryItems).Sum(i => (decimal?)i.QuantityInStock * i.Product.UnitPrice) ?? 0m,
                AvgPrice = c.Products.Any() ? c.Products.Average(p => p.UnitPrice) : 0m
            })
            .OrderByDescending(x => x.TotalValue)
            .ToList();

        Console.WriteLine($"{"Категорія товару",-28} | {"Товарів",7} | {"Запас (од)",11} | {"Сер. ціна, грн",15} | {"Сумарна вартість",17}");
        Console.WriteLine(new string('-', 88));

        foreach (var item in query)
        {
            Console.WriteLine($"{item.Category,-28} | {item.ProductCount,7} | {item.TotalStockUnits,11:N0} | {item.AvgPrice,15:N2} | {item.TotalValue,17:N2}");
        }

        Console.WriteLine(new string('-', 88));
        Console.WriteLine($"Разом по складу: Категорій: {query.Count}, Одиниць: {query.Sum(x => x.TotalStockUnits):N0}, Вартість: {query.Sum(x => x.TotalValue):N2} грн.\n");
    }

    public static void ExecuteQuery2(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ЗАПИТ 2: Контроль критичних залишків товарів (Дефіцит та поповнення)          ");
        Console.WriteLine("  (LINQ Filtering Where Stock <= MinStockLevel, Multi-Table Projection)         ");
        Console.WriteLine("================================================================================");

        var query = context.Inventory
            .Include(i => i.Warehouse)
            .Include(i => i.Product)
            .ThenInclude(p => p.Category)
            .Where(i => i.QuantityInStock <= i.MinStockLevel)
            .Select(i => new
            {
                Warehouse = i.Warehouse.WarehouseName,
                i.Product.Sku,
                i.Product.ProductName,
                Category = i.Product.Category.CategoryName,
                i.QuantityInStock,
                i.MinStockLevel,
                Deficit = i.MinStockLevel - i.QuantityInStock,
                i.Product.Unit,
                ReorderCost = (i.MinStockLevel - i.QuantityInStock + 10) * i.Product.UnitPrice
            })
            .OrderByDescending(x => x.Deficit)
            .ToList();

        Console.WriteLine($"{"Складське приміщення",-30} | {"Артикул",-12} | {"Назва товару",-25} | {"Залишок",8} | {"Мін.",6} | {"Дефіцит",8}");
        Console.WriteLine(new string('-', 98));

        foreach (var item in query)
        {
            Console.WriteLine($"{item.Warehouse,-30} | {item.Sku,-12} | {item.ProductName,-25} | {item.QuantityInStock,8} | {item.MinStockLevel,6} | {item.Deficit,8}");
        }

        Console.WriteLine(new string('-', 98));
        Console.WriteLine($"Знайдено критичних позицій: {query.Count}. Потрібно негайне оформлення замовлення постачальникам.\n");
    }

    public static void ExecuteQuery3(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ЗАПИТ 3: Комплексна статистика поставок за контрагентами                     ");
        Console.WriteLine("  (LINQ Multi-Join Suppliers, Deliveries, DeliveryDetails, Products)            ");
        Console.WriteLine("================================================================================");

        var query = context.Suppliers
            .Select(s => new
            {
                Supplier = s.CompanyName,
                City = s.Address,
                DeliveriesCount = s.Deliveries.Count(),
                TotalDeliveredAmount = s.Deliveries.Sum(d => (decimal?)d.TotalAmount) ?? 0m,
                TotalItemsShipped = s.Deliveries.SelectMany(d => d.DeliveryDetails).Sum(dd => (int?)dd.Quantity) ?? 0,
                AvgDeliveryCost = s.Deliveries.Any() ? s.Deliveries.Average(d => d.TotalAmount) : 0m
            })
            .OrderByDescending(x => x.TotalDeliveredAmount)
            .ToList();

        Console.WriteLine($"{"Постачальник",-26} | {"Поставок",9} | {"Всього одиниць",15} | {"Середній чек, грн",18} | {"Загальна сума, грн",19}");
        Console.WriteLine(new string('-', 95));

        foreach (var item in query)
        {
            Console.WriteLine($"{item.Supplier,-26} | {item.DeliveriesCount,9} | {item.TotalItemsShipped,15:N0} | {item.AvgDeliveryCost,18:N2} | {item.TotalDeliveredAmount,19:N2}");
        }

        Console.WriteLine(new string('-', 95));
        Console.WriteLine($"Всього оборот за поставками: {query.Sum(x => x.TotalDeliveredAmount):N2} грн. Відвантажено позицій: {query.Sum(x => x.TotalItemsShipped):N0} од.\n");
    }

    public static void ExecuteQuery4(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ЗАПИТ 4: Зведена таблиця розподілу складських запасів (Pivot Matrix)          ");
        Console.WriteLine("  (Cross-Tabular Grouping: Warehouse vs Categories)                             ");
        Console.WriteLine("================================================================================");

        var categories = context.Categories.OrderBy(c => c.Id).ToList();
        var warehouses = context.Warehouses.Include(w => w.InventoryItems).ThenInclude(i => i.Product).ToList();

        Console.Write($"{"Складське приміщення",-32} |");
        foreach (var c in categories)
        {
            string shortName = c.CategoryName.Length > 12 ? c.CategoryName.Substring(0, 10) + ".." : c.CategoryName;
            Console.Write($"{shortName,13} |");
        }
        Console.WriteLine($"{"Разом (од)",12}");
        Console.WriteLine(new string('-', 34 + categories.Count * 16 + 13));

        foreach (var w in warehouses)
        {
            Console.Write($"{w.WarehouseName,-32} |");
            int rowTotal = 0;
            foreach (var c in categories)
            {
                int count = w.InventoryItems
                    .Where(i => i.Product.CategoryId == c.Id)
                    .Sum(i => i.QuantityInStock);
                rowTotal += count;
                Console.Write($"{count,13:N0} |");
            }
            Console.WriteLine($"{rowTotal,12:N0}");
        }

        Console.WriteLine(new string('-', 34 + categories.Count * 16 + 13));
        Console.WriteLine("Зведена відомість демонструє розподіл фізичних товарних запасів по логістичних вузлах.\n");
    }

    public static void ExecuteQuery5(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ЗАПИТ 5: Розширений пошук та аналітика поставок за діапазоном дат             ");
        Console.WriteLine("  (LINQ Dynamic Filter, Date Range & Status Filtering)                          ");
        Console.WriteLine("================================================================================");

        var startDate = new DateTime(2024, 10, 1);
        var endDate = new DateTime(2024, 10, 31);
        var requiredStatus = "Прийнято";

        var query = context.Deliveries
            .Include(d => d.Supplier)
            .Include(d => d.Warehouse)
            .Include(d => d.DeliveryDetails)
            .ThenInclude(dd => dd.Product)
            .Where(d => d.DeliveryDate >= startDate && d.DeliveryDate <= endDate && d.Status == requiredStatus)
            .OrderBy(d => d.DeliveryDate)
            .ToList();

        Console.WriteLine($"Критерії фільтрації: період з {startDate:dd.MM.yyyy} по {endDate:dd.MM.yyyy}, статус: '{requiredStatus}'\n");
        Console.WriteLine($"{"ID",-4} | {"Дата",-10} | {"Постачальник",-24} | {"Склад отримання",-28} | {"Позицій",8} | {"Сума, грн",14}");
        Console.WriteLine(new string('-', 98));

        foreach (var d in query)
        {
            Console.WriteLine($"{d.Id,-4} | {d.DeliveryDate,-10:dd.MM.yyyy} | {d.Supplier.CompanyName,-24} | {d.Warehouse.WarehouseName,-28} | {d.DeliveryDetails.Count,8} | {d.TotalAmount,14:N2}");
        }

        Console.WriteLine(new string('-', 98));
        Console.WriteLine($"Знайдено успішно прийнятих поставок: {query.Count}. Загальна сума оприбуткування: {query.Sum(x => x.TotalAmount):N2} грн.\n");
    }

    // ==========================================
    // CRUD ОПЕРАЦІЇ НАД 5 СУТНОСТЯМИ
    // ==========================================

    public static void DemoCrudOperations(WarehouseContext context)
    {
        Console.WriteLine("\n================================================================================");
        Console.WriteLine("  ДЕМОНСТРАЦІЯ ОПЕРАЦІЙ CRUD ДЛЯ 5 СУТНОСТЕЙ (CREATE, READ, UPDATE, DELETE)    ");
        Console.WriteLine("================================================================================");

        // --- 1. СУТНІСТЬ CATEGORIES ---
        Console.WriteLine("\n--- [1/5] CRUD: Категорії товарів (Categories) ---");
        var newCat = new Category { CategoryName = "Опалювальне обладнання", Description = "Котли, радіатори, термостати" };
        context.Categories.Add(newCat);
        context.SaveChanges();
        Console.WriteLine($"[CREATE] Додано категорію ID={newCat.Id}, Назва='{newCat.CategoryName}'.");

        var readCat = context.Categories.First(c => c.Id == newCat.Id);
        Console.WriteLine($"[READ] Отримано категорію ID={readCat.Id}, Опис='{readCat.Description}'.");

        readCat.Description = "Сучасні енергоефективні котли та радіатори";
        context.SaveChanges();
        Console.WriteLine($"[UPDATE] Оновлено опис категорії ID={readCat.Id}.");

        context.Categories.Remove(readCat);
        context.SaveChanges();
        Console.WriteLine($"[DELETE] Категорію ID={readCat.Id} успішно видалено. Наявність у БД: {context.Categories.Any(c => c.Id == readCat.Id)}.");

        // --- 2. СУТНІСТЬ SUPPLIERS ---
        Console.WriteLine("\n--- [2/5] CRUD: Постачальники (Suppliers) ---");
        var newSup = new Supplier
        {
            CompanyName = "ТОВ ЕнергоТепло Захід",
            ContactPerson = "Марченко Олег Павлович",
            Phone = "+380322998877",
            Email = "sales@energoteplo.ua",
            Address = "м. Тернопіль, вул. Промислова, 14"
        };
        context.Suppliers.Add(newSup);
        context.SaveChanges();
        Console.WriteLine($"[CREATE] Додано постачальника ID={newSup.Id}, Компанія='{newSup.CompanyName}'.");

        var readSup = context.Suppliers.First(s => s.Id == newSup.Id);
        Console.WriteLine($"[READ] Отримано постачальника ID={readSup.Id}, Контакт='{readSup.ContactPerson}'.");

        readSup.Phone = "+380800334455";
        context.SaveChanges();
        Console.WriteLine($"[UPDATE] Телефон оновлено на '{readSup.Phone}'.");

        context.Suppliers.Remove(readSup);
        context.SaveChanges();
        Console.WriteLine($"[DELETE] Постачальника ID={newSup.Id} успішно видалено. Наявність у БД: {context.Suppliers.Any(s => s.Id == newSup.Id)}.");

        // --- 3. СУТНІСТЬ WAREHOUSES ---
        Console.WriteLine("\n--- [3/5] CRUD: Складські приміщення (Warehouses) ---");
        var newWh = new Warehouse
        {
            WarehouseName = "Склад матеріалів Харків-Південь",
            Location = "м. Харків, вул. Морозова, 18",
            CapacityM3 = 7500,
            ManagerName = "Соколов Артем Ігорович"
        };
        context.Warehouses.Add(newWh);
        context.SaveChanges();
        Console.WriteLine($"[CREATE] Додано склад ID={newWh.Id}, Назва='{newWh.WarehouseName}', Місткість={newWh.CapacityM3} м3.");

        var readWh = context.Warehouses.First(w => w.Id == newWh.Id);
        Console.WriteLine($"[READ] Отримано склад ID={readWh.Id}, Керівник='{readWh.ManagerName}'.");

        readWh.CapacityM3 = 8200;
        context.SaveChanges();
        Console.WriteLine($"[UPDATE] Місткість складу оновлено на {readWh.CapacityM3} м3.");

        context.Warehouses.Remove(readWh);
        context.SaveChanges();
        Console.WriteLine($"[DELETE] Склад ID={newWh.Id} успішно видалено. Наявність у БД: {context.Warehouses.Any(w => w.Id == newWh.Id)}.");

        // --- 4. СУТНІСТЬ PRODUCTS ---
        Console.WriteLine("\n--- [4/5] CRUD: Товари (Products) ---");
        var newProd = new Product
        {
            Sku = "EL-GEN-3500",
            ProductName = "Генератор бензиновий Hyundai HHY 3050F",
            CategoryId = 2, // Електроінструмент
            Unit = "шт",
            UnitPrice = 18500.00m
        };
        context.Products.Add(newProd);
        context.SaveChanges();
        Console.WriteLine($"[CREATE] Додано товар ID={newProd.Id}, SKU='{newProd.Sku}', Назва='{newProd.ProductName}'.");

        var readProd = context.Products.First(p => p.Id == newProd.Id);
        Console.WriteLine($"[READ] Отримано товар ID={readProd.Id}, Ціна={readProd.UnitPrice:N2} грн.");

        readProd.UnitPrice = 17900.00m;
        context.SaveChanges();
        Console.WriteLine($"[UPDATE] Ціну товару оновлено на {readProd.UnitPrice:N2} грн.");

        context.Products.Remove(readProd);
        context.SaveChanges();
        Console.WriteLine($"[DELETE] Товар ID={newProd.Id} успішно видалено. Наявність у БД: {context.Products.Any(p => p.Id == newProd.Id)}.");

        // --- 5. СУТНІСТЬ DELIVERIES ---
        Console.WriteLine("\n--- [5/5] CRUD: Документи поставок (Deliveries) ---");
        var newDeliv = new Delivery
        {
            SupplierId = 1,
            WarehouseId = 1,
            DeliveryDate = DateTime.Now.Date,
            Status = "Очікується",
            TotalAmount = 25000.00m
        };
        context.Deliveries.Add(newDeliv);
        context.SaveChanges();
        Console.WriteLine($"[CREATE] Додано поставку ID={newDeliv.Id}, Дата={newDeliv.DeliveryDate:dd.MM.yyyy}, Статус='{newDeliv.Status}'.");

        var readDeliv = context.Deliveries.First(d => d.Id == newDeliv.Id);
        Console.WriteLine($"[READ] Отримано поставку ID={readDeliv.Id}, Сума={readDeliv.TotalAmount:N2} грн.");

        readDeliv.Status = "Прийнято";
        readDeliv.TotalAmount = 27500.00m;
        context.SaveChanges();
        Console.WriteLine($"[UPDATE] Статус поставки оновлено на '{readDeliv.Status}', Сума оновлена на {readDeliv.TotalAmount:N2} грн.");

        context.Deliveries.Remove(readDeliv);
        context.SaveChanges();
        Console.WriteLine($"[DELETE] Поставку ID={newDeliv.Id} успішно видалено. Наявність у БД: {context.Deliveries.Any(d => d.Id == newDeliv.Id)}.");

        Console.WriteLine("\n[ПІДСУМОК CRUD]: Усі 5 операцій створення, читання, оновлення та видалення виконані успішно.");
    }
}
