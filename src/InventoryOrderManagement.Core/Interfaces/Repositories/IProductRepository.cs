using InventoryOrderManagement.Core.DTOs.Products;
using InventoryOrderManagement.Core.Entities;

namespace InventoryOrderManagement.Core.Interfaces.Repositories;

public interface IProductRepository : IRepository<Product>
{
    Task<Product?> GetActiveByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdWithCategoryAsync(int id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Product> Products, int TotalCount)> SearchAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<bool> SkuExistsAsync(string sku, int? excludeProductId = null, CancellationToken cancellationToken = default);
}
