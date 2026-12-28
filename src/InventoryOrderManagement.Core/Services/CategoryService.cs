using InventoryOrderManagement.Core.DTOs.Categories;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Interfaces.Services;

namespace InventoryOrderManagement.Core.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;

    public CategoryService(ICategoryRepository categoryRepository)
    {
        _categoryRepository = categoryRepository;
    }

    public async Task<IReadOnlyList<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.ListAsync(cancellationToken);
        return categories.OrderBy(category => category.Name).Select(MapToDto).ToList();
    }

    public async Task<CategoryDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await GetCategoryOrThrowAsync(id, cancellationToken);
        return MapToDto(category);
    }

    public async Task<CategoryDto> CreateAsync(CreateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var name = request.Name.Trim();

        if (await _categoryRepository.NameExistsAsync(name, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        var category = new Category
        {
            Name = name,
            Description = NormalizeOptional(request.Description)
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return MapToDto(category);
    }

    public async Task<CategoryDto> UpdateAsync(int id, UpdateCategoryRequest request, CancellationToken cancellationToken = default)
    {
        var category = await GetCategoryOrThrowAsync(id, cancellationToken);
        var name = request.Name.Trim();

        if (await _categoryRepository.NameExistsAsync(name, id, cancellationToken))
        {
            throw new ConflictException($"A category named '{name}' already exists.");
        }

        category.Name = name;
        category.Description = NormalizeOptional(request.Description);

        _categoryRepository.Update(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return MapToDto(category);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await GetCategoryOrThrowAsync(id, cancellationToken);

        if (await _categoryRepository.HasProductsAsync(id, cancellationToken))
        {
            throw new ConflictException("Category cannot be deleted because it still has products.");
        }

        _categoryRepository.Remove(category);
        await _categoryRepository.SaveChangesAsync(cancellationToken);
    }

    private async Task<Category> GetCategoryOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _categoryRepository.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static CategoryDto MapToDto(Category category)
    {
        return new CategoryDto(
            category.Id,
            category.Name,
            category.Description,
            category.CreatedAt,
            category.UpdatedAt);
    }
}
