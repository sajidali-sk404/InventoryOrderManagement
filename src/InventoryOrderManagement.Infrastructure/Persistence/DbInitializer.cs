using InventoryOrderManagement.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Persistence;

/// <summary>
/// Applies pending migrations and adds sample data. Called only in the Development environment.
/// </summary>
public static class DbInitializer
{
    public static async Task InitializeAsync(InventoryDbContext context, CancellationToken cancellationToken = default)
    {
        await context.Database.MigrateAsync(cancellationToken);

        if (await context.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var electronics = new Category
        {
            Name = "Electronics",
            Description = "Computer accessories and consumer electronics."
        };

        var officeSupplies = new Category
        {
            Name = "Office Supplies",
            Description = "Everyday consumables and stationery for the office."
        };

        var furniture = new Category
        {
            Name = "Furniture",
            Description = "Desks, chairs, and other workplace furniture."
        };

        context.Categories.AddRange(electronics, officeSupplies, furniture);

        context.Products.AddRange(
            CreateProduct("Wireless Mouse", "ELEC-001", "Ergonomic wireless mouse with a USB receiver.", 29.99m, 120, 20, electronics),
            CreateProduct("Mechanical Keyboard", "ELEC-002", "Tenkeyless mechanical keyboard with tactile switches.", 89.99m, 45, 10, electronics),
            CreateProduct("USB-C Hub", "ELEC-003", "Seven-port USB-C hub with HDMI and card readers.", 49.50m, 8, 10, electronics),
            CreateProduct("27-inch Monitor", "ELEC-004", "QHD IPS monitor with slim bezels.", 249.99m, 12, 5, electronics),
            CreateProduct("Noise Cancelling Headphones", "ELEC-005", "Over-ear wireless headphones with active noise cancelling.", 199.00m, 6, 8, electronics),
            CreateProduct("A4 Copy Paper", "OFF-001", "Box of five reams of 80gsm white copy paper.", 26.50m, 200, 50, officeSupplies),
            CreateProduct("Gel Ink Pens", "OFF-002", "Pack of twelve blue retractable gel pens.", 12.99m, 75, 20, officeSupplies),
            CreateProduct("Heavy-Duty Stapler", "OFF-003", "Desktop stapler with a 50-sheet capacity.", 17.25m, 30, 10, officeSupplies),
            CreateProduct("Ergonomic Office Chair", "FURN-001", "Adjustable mesh chair with lumbar support.", 299.00m, 9, 3, furniture),
            CreateProduct("Standing Desk", "FURN-002", "Electric height-adjustable desk with memory presets.", 449.00m, 4, 5, furniture));

        context.Customers.AddRange(
            new Customer
            {
                FullName = "Ayesha Khan",
                Email = "ayesha.khan@example.com",
                Phone = "+92-300-5550101",
                Address = "12 Garden Avenue, Lahore"
            },
            new Customer
            {
                FullName = "Daniel Carter",
                Email = "daniel.carter@example.com",
                Phone = "+1-555-0102",
                Address = "48 Oak Street, Austin, TX"
            },
            new Customer
            {
                FullName = "Sofia Martinez",
                Email = "sofia.martinez@example.com",
                Phone = "+34-600-555-0103",
                Address = "9 Calle Mayor, Madrid"
            });

        await context.SaveChangesAsync(cancellationToken);
    }

    private static Product CreateProduct(
        string name,
        string sku,
        string description,
        decimal price,
        int stockQuantity,
        int reorderLevel,
        Category category)
    {
        var product = new Product
        {
            Name = name,
            Sku = sku,
            Description = description,
            Price = price,
            ReorderLevel = reorderLevel,
            Category = category
        };

        product.SetInitialStock(stockQuantity);
        return product;
    }
}
