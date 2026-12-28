using InventoryOrderManagement.Core.DTOs.Products;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Repositories;

public sealed class ProductRepository : Repository<Product>, IProductRepository
{
    public ProductRepository(InventoryDbContext context) : base(context)
    {
    }

    public Task<Product?> GetActiveByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        return Context.Products
            .Include(product => product.Category)
            .FirstOrDefaultAsync(product => product.Id == id && product.IsActive, cancellationToken);
    }

    public Task<Product?> GetByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default)
    {
        return Context.Products
            .Include(product => product.Category)
            .FirstOrDefaultAsync(product => product.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<Product> Products, int TotalCount)> SearchAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var productsQuery = Context.Products
            .AsNoTracking()
            .Include(product => product.Category)
            .Where(product => product.IsActive);

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            var term = query.Search.Trim().ToLower();
            productsQuery = productsQuery.Where(product =>
                product.Name.ToLower().Contains(term) || product.Sku.ToLower().Contains(term));
        }

        if (query.CategoryId.HasValue)
        {
            productsQuery = productsQuery.Where(product => product.CategoryId == query.CategoryId.Value);
        }

        if (query.LowStockOnly)
        {
            productsQuery = productsQuery.Where(product => product.StockQuantity <= product.ReorderLevel);
        }

        var totalCount = await productsQuery.CountAsync(cancellationToken);
        var products = await productsQuery
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (products, totalCount);
    }

    public Task<bool> SkuExistsAsync(
        string sku,
        int? excludeProductId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedSku = sku.Trim().ToLower();

        return Context.Products.AnyAsync(
            product => product.Sku.ToLower() == normalizedSku
                && (!excludeProductId.HasValue || product.Id != excludeProductId.Value),
            cancellationToken);
    }
}
