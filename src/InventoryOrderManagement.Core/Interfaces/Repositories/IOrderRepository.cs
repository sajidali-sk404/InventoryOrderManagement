using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.Entities;

namespace InventoryOrderManagement.Core.Interfaces.Repositories;

public interface IOrderRepository : IRepository<Order>
{
    Task<Order?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default);

    Task<(IReadOnlyList<Order> Orders, int TotalCount)> SearchAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default);
}
