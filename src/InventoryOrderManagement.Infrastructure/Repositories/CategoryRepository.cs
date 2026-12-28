using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Repositories;

public sealed class CategoryRepository : Repository<Category>, ICategoryRepository
{
    public CategoryRepository(InventoryDbContext context) : base(context)
    {
    }

    public Task<bool> NameExistsAsync(
        string name,
        int? excludeCategoryId = null,
        CancellationToken cancellationToken = default)
    {
        // SQL Server is normally case-insensitive, but SQLite (used in tests) is not.
        // Comparing lower-cased values keeps both providers consistent.
        var normalizedName = name.Trim().ToLower();

        return Context.Categories.AnyAsync(
            category => category.Name.ToLower() == normalizedName
                && (!excludeCategoryId.HasValue || category.Id != excludeCategoryId.Value),
            cancellationToken);
    }

    public Task<bool> HasProductsAsync(int categoryId, CancellationToken cancellationToken = default)
    {
        return Context.Products.AnyAsync(product => product.CategoryId == categoryId, cancellationToken);
    }
}
