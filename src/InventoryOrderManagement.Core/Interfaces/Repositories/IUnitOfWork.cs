namespace InventoryOrderManagement.Core.Interfaces.Repositories;

/// <summary>
/// Coordinates work that spans more than one repository, such as creating an order.
/// </summary>
public interface IUnitOfWork
{
    Task<ITransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
