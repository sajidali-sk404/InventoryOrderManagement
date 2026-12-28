using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace InventoryOrderManagement.Infrastructure.Repositories;

public sealed class OrderRepository : Repository<Order>, IOrderRepository
{
    public OrderRepository(InventoryDbContext context) : base(context)
    {
    }

    public Task<Order?> GetByIdWithDetailsAsync(int id, CancellationToken cancellationToken = default)
    {
        return Context.Orders
            .Include(order => order.Customer)
            .Include(order => order.Items)
                .ThenInclude(item => item.Product)
            .FirstOrDefaultAsync(order => order.Id == id, cancellationToken);
    }

    public async Task<(IReadOnlyList<Order> Orders, int TotalCount)> SearchAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var ordersQuery = Context.Orders
            .AsNoTracking()
            .Include(order => order.Customer)
            .AsQueryable();

        if (query.Status.HasValue)
        {
            ordersQuery = ordersQuery.Where(order => order.Status == query.Status.Value);
        }

        if (query.CustomerId.HasValue)
        {
            ordersQuery = ordersQuery.Where(order => order.CustomerId == query.CustomerId.Value);
        }

        if (query.From.HasValue)
        {
            ordersQuery = ordersQuery.Where(order => order.OrderDate >= query.From.Value);
        }

        if (query.To.HasValue)
        {
            ordersQuery = ordersQuery.Where(order => order.OrderDate <= query.To.Value);
        }

        var totalCount = await ordersQuery.CountAsync(cancellationToken);
        var orders = await ordersQuery
            .OrderByDescending(order => order.OrderDate)
            .ThenByDescending(order => order.Id)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(cancellationToken);

        return (orders, totalCount);
    }
}
