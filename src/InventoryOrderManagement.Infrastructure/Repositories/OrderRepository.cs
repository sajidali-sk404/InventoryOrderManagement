using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;

namespace InventoryOrderManagement.Infrastructure.Repositories;

public sealed class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(InventoryDbContext context) : base(context)
    {
    }
}
