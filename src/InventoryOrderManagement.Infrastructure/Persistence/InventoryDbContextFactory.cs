using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace InventoryOrderManagement.Infrastructure.Persistence;

/// <summary>
/// Lets the EF Core CLI create migrations without starting the API project or needing real credentials.
/// </summary>
public class InventoryDbContextFactory : IDesignTimeDbContextFactory<InventoryDbContext>
{
    public InventoryDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<InventoryDbContext>();
        optionsBuilder.UseSqlServer(
            "Server=localhost;Database=InventoryOrderDb;Trusted_Connection=True;TrustServerCertificate=True",
            sqlOptions => sqlOptions.MigrationsAssembly(typeof(InventoryDbContext).Assembly.FullName));

        return new InventoryDbContext(optionsBuilder.Options);
    }
}
