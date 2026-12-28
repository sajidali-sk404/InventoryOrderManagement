using InventoryOrderManagement.Core.DTOs.Common;
using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.Enums;

namespace InventoryOrderManagement.Core.Interfaces.Services;

public interface IOrderService
{
    Task<PagedResult<OrderSummaryDto>> GetAllAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default);

    Task<OrderDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

    Task<OrderDto> UpdateStatusAsync(int id, OrderStatus newStatus, CancellationToken cancellationToken = default);

    Task<OrderDto> CancelAsync(int id, CancellationToken cancellationToken = default);
}
