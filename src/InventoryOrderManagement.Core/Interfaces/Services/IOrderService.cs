using InventoryOrderManagement.Core.DTOs.Orders;

namespace InventoryOrderManagement.Core.Interfaces.Services;

public interface IOrderService
{
    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);
}
