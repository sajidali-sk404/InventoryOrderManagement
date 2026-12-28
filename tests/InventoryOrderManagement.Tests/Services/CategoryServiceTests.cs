using FluentAssertions;
using InventoryOrderManagement.Core.DTOs.Categories;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Services;
using InventoryOrderManagement.Infrastructure.Repositories;
using InventoryOrderManagement.Tests.Support;

namespace InventoryOrderManagement.Tests.Services;

public class CategoryServiceTests
{
    [Fact]
    public async Task GetAllAsync_WhenCategoriesExist_ReturnsCategoriesOrderedByName()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Categories.AddRange(
            new Category { Name = "Furniture" },
            new Category { Name = "Electronics" });
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var result = await service.GetAllAsync();

        // Assert
        result.Select(category => category.Name).Should().ContainInOrder("Electronics", "Furniture");
    }

    [Fact]
    public async Task GetByIdAsync_WhenCategoryDoesNotExist_ThrowsNotFoundException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.GetByIdAsync(999);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task CreateAsync_ValidRequest_TrimsFieldsAndPersistsCategory()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var service = CreateService(database);
        var request = new CreateCategoryRequest
        {
            Name = "  Office Supplies  ",
            Description = "  Pens and paper  "
        };

        // Act
        var result = await service.CreateAsync(request);

        // Assert
        result.Id.Should().BeGreaterThan(0);
        result.Name.Should().Be("Office Supplies");
        result.Description.Should().Be("Pens and paper");

        database.Context.Categories.AsEnumerable().Should().ContainSingle(category => category.Name == "Office Supplies");
    }

    [Fact]
    public async Task CreateAsync_DuplicateNameIgnoringCase_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        database.Context.Categories.Add(new Category { Name = "Electronics" });
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new CreateCategoryRequest { Name = " electronics " };

        // Act
        var act = () => service.CreateAsync(request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*already exists*");
    }

    [Fact]
    public async Task UpdateAsync_ExistingCategory_UpdatesNameAndDescription()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = new Category { Name = "Old Name", Description = "Old description" };
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new UpdateCategoryRequest { Name = "New Name", Description = "New description" };

        // Act
        var result = await service.UpdateAsync(category.Id, request);

        // Assert
        result.Name.Should().Be("New Name");
        result.Description.Should().Be("New description");
        database.Context.Categories.AsEnumerable().Single(item => item.Id == category.Id)
            .Name.Should().Be("New Name");
    }

    [Fact]
    public async Task UpdateAsync_DuplicateName_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var electronics = new Category { Name = "Electronics" };
        var furniture = new Category { Name = "Furniture" };
        database.Context.Categories.AddRange(electronics, furniture);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);
        var request = new UpdateCategoryRequest { Name = "electronics" };

        // Act
        var act = () => service.UpdateAsync(furniture.Id, request);

        // Assert
        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task DeleteAsync_WhenCategoryHasProducts_ThrowsConflictException()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = new Category { Name = "Electronics" };
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();

        var product = new Product
        {
            Name = "Wireless Mouse",
            Sku = "ELEC-001",
            Price = 29.99m,
            ReorderLevel = 5,
            CategoryId = category.Id
        };
        product.SetInitialStock(10);
        database.Context.Products.Add(product);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        var act = () => service.DeleteAsync(category.Id);

        // Assert
        await act.Should().ThrowAsync<ConflictException>()
            .WithMessage("*still has products*");
    }

    [Fact]
    public async Task DeleteAsync_WhenCategoryIsEmpty_RemovesCategory()
    {
        // Arrange
        await using var database = await TestDatabase.CreateAsync();
        var category = new Category { Name = "Temporary" };
        database.Context.Categories.Add(category);
        await database.Context.SaveChangesAsync();
        var service = CreateService(database);

        // Act
        await service.DeleteAsync(category.Id);

        // Assert
        database.Context.Categories.AsEnumerable().Should().NotContain(item => item.Id == category.Id);
    }

    private static CategoryService CreateService(TestDatabase database)
    {
        return new CategoryService(new CategoryRepository(database.Context));
    }
}
