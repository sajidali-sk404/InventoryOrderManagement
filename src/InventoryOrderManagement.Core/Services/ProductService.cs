using InventoryOrderManagement.Core.Constants;
using InventoryOrderManagement.Core.DTOs.Common;
using InventoryOrderManagement.Core.DTOs.Products;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace InventoryOrderManagement.Core.Services;

public sealed class ProductService : IProductService
{
    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ILogger<ProductService> _logger;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        ILogger<ProductService> logger)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _logger = logger;
    }

    public async Task<PagedResult<ProductDto>> GetAllAsync(
        ProductQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var normalizedQuery = new ProductQueryParameters
        {
            Search = query.Search,
            CategoryId = query.CategoryId,
            Page = page,
            PageSize = pageSize,
            LowStockOnly = query.LowStockOnly
        };

        var (products, totalCount) = await _productRepository.SearchAsync(normalizedQuery, cancellationToken);
        var items = products.Select(MapToDto).ToList();

        return new PagedResult<ProductDto>(items, page, pageSize, totalCount);
    }

    public async Task<ProductDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await GetActiveProductOrThrowAsync(id, cancellationToken);
        return MapToDto(product);
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var sku = NormalizeSku(request.Sku);

        if (await _productRepository.SkuExistsAsync(sku, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{sku}' already exists.");
        }

        var category = await GetCategoryOrThrowAsync(request.CategoryId, cancellationToken);
        var product = new Product
        {
            Name = request.Name.Trim(),
            Sku = sku,
            Description = NormalizeOptional(request.Description),
            Price = request.Price,
            ReorderLevel = request.ReorderLevel,
            CategoryId = category.Id,
            Category = category
        };
        product.SetInitialStock(request.StockQuantity);

        if (request.StockQuantity > 0)
        {
            product.StockMovements.Add(new StockMovement
            {
                Change = request.StockQuantity,
                Reason = StockMovementReasons.InitialStock
            });
        }

        await _productRepository.AddAsync(product, cancellationToken);
        await _productRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Product {ProductId} ({Sku}) created with initial stock {Stock}.",
            product.Id, product.Sku, product.StockQuantity);
        LogLowStockIfNeeded(product);

        return MapToDto(product);
    }

    public async Task<ProductDto> UpdateAsync(
        int id,
        UpdateProductRequest request,
        CancellationToken cancellationToken = default)
    {
        var product = await GetActiveProductOrThrowAsync(id, cancellationToken);
        var sku = NormalizeSku(request.Sku);

        if (await _productRepository.SkuExistsAsync(sku, id, cancellationToken))
        {
            throw new ConflictException($"A product with SKU '{sku}' already exists.");
        }

        var category = await GetCategoryOrThrowAsync(request.CategoryId, cancellationToken);
        product.Name = request.Name.Trim();
        product.Sku = sku;
        product.Description = NormalizeOptional(request.Description);
        product.Price = request.Price;
        product.ReorderLevel = request.ReorderLevel;
        product.CategoryId = category.Id;
        product.Category = category;

        await _productRepository.SaveChangesAsync(cancellationToken);
        return MapToDto(product);
    }

    public async Task<ProductDto> AdjustStockAsync(
        int id,
        AdjustStockRequest request,
        CancellationToken cancellationToken = default)
    {
        if (request.Change == 0)
        {
            throw new DomainException("Stock change cannot be zero.");
        }

        var product = await GetActiveProductOrThrowAsync(id, cancellationToken);

        if (request.Change > 0)
        {
            product.IncreaseStock(request.Change);
        }
        else
        {
            product.DecreaseStock(-request.Change);
        }

        var reason = request.Reason.Trim();
        product.StockMovements.Add(new StockMovement
        {
            ProductId = product.Id,
            Change = request.Change,
            Reason = reason
        });

        await _productRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Stock adjusted for product {ProductId} ({Sku}) by {Change}. New stock: {Stock}.",
            product.Id, product.Sku, request.Change, product.StockQuantity);
        LogLowStockIfNeeded(product);

        return MapToDto(product);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await GetActiveProductOrThrowAsync(id, cancellationToken);
        product.Deactivate();

        await _productRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Product {ProductId} ({Sku}) soft-deleted.", product.Id, product.Sku);
    }

    private async Task<Product> GetActiveProductOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _productRepository.GetActiveByIdWithCategoryAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Product), id);
    }

    private async Task<Category> GetCategoryOrThrowAsync(int categoryId, CancellationToken cancellationToken)
    {
        return await _categoryRepository.GetByIdAsync(categoryId, cancellationToken)
            ?? throw new DomainException($"Category {categoryId} does not exist.");
    }

    private void LogLowStockIfNeeded(Product product)
    {
        if (product.IsLowStock())
        {
            _logger.LogWarning("Low stock for product {ProductId} ({Sku}): {Stock} remaining, reorder level {ReorderLevel}.",
                product.Id, product.Sku, product.StockQuantity, product.ReorderLevel);
        }
    }

    private static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static ProductDto MapToDto(Product product)
    {
        return new ProductDto(
            product.Id,
            product.Name,
            product.Sku,
            product.Description,
            product.Price,
            product.StockQuantity,
            product.ReorderLevel,
            product.CategoryId,
            product.Category.Name,
            product.IsActive,
            product.IsLowStock(),
            product.CreatedAt,
            product.UpdatedAt);
    }
}
