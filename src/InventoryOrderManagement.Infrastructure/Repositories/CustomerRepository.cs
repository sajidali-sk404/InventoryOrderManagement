using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Repositories;

public sealed class CustomerRepository : Repository<Customer>, ICustomerRepository
{
    public CustomerRepository(InventoryDbContext context) : base(context)
    {
    }

    public Task<bool> EmailExistsAsync(
        string email,
        int? excludeCustomerId = null,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = email.Trim().ToLower();

        return Context.Customers.AnyAsync(
            customer => customer.Email.ToLower() == normalizedEmail
                && (!excludeCustomerId.HasValue || customer.Id != excludeCustomerId.Value),
            cancellationToken);
    }

    public Task<bool> HasOrdersAsync(int customerId, CancellationToken cancellationToken = default)
    {
        return Context.Orders.AnyAsync(order => order.CustomerId == customerId, cancellationToken);
    }
}
