namespace InventoryOrderManagement.Core.Interfaces.Repositories;

/// <summary>
/// Database transaction abstraction so Core services do not depend on EF Core types.
/// </summary>
public interface ITransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
