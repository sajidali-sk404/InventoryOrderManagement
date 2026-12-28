using InventoryOrderManagement.Core.Entities;

namespace InventoryOrderManagement.Core.Interfaces.Repositories;

public interface ICustomerRepository : IRepository<Customer>
{
    Task<bool> EmailExistsAsync(string email, int? excludeCustomerId = null, CancellationToken cancellationToken = default);

    Task<bool> HasOrdersAsync(int customerId, CancellationToken cancellationToken = default);
}
