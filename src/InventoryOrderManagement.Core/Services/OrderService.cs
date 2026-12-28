using InventoryOrderManagement.Core.Constants;
using InventoryOrderManagement.Core.Discounts;
using InventoryOrderManagement.Core.DTOs.Common;
using InventoryOrderManagement.Core.DTOs.Orders;
using InventoryOrderManagement.Core.Entities;
using InventoryOrderManagement.Core.Enums;
using InventoryOrderManagement.Core.Exceptions;
using InventoryOrderManagement.Core.Interfaces.Repositories;
using InventoryOrderManagement.Core.Interfaces.Services;
using Microsoft.Extensions.Logging;

namespace InventoryOrderManagement.Core.Services;

public sealed class OrderService : IOrderService
{
    private const int OrderNumberSuffixLength = 8;

    private readonly IOrderRepository _orderRepository;
    private readonly IProductRepository _productRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ILogger<OrderService> _logger;

    public OrderService(
        IOrderRepository orderRepository,
        IProductRepository productRepository,
        ICustomerRepository customerRepository,
        IUnitOfWork unitOfWork,
        ILogger<OrderService> logger)
    {
        _orderRepository = orderRepository;
        _productRepository = productRepository;
        _customerRepository = customerRepository;
        _unitOfWork = unitOfWork;
        _logger = logger;
    }

    public async Task<PagedResult<OrderSummaryDto>> GetAllAsync(
        OrderQueryParameters query,
        CancellationToken cancellationToken = default)
    {
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 100);
        var normalizedQuery = new OrderQueryParameters
        {
            Status = query.Status,
            CustomerId = query.CustomerId,
            From = query.From,
            To = query.To,
            Page = page,
            PageSize = pageSize
        };

        var (orders, totalCount) = await _orderRepository.SearchAsync(normalizedQuery, cancellationToken);
        var items = orders.Select(MapToSummaryDto).ToList();

        return new PagedResult<OrderSummaryDto>(items, page, pageSize, totalCount);
    }

    public async Task<OrderDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var order = await GetOrderWithDetailsOrThrowAsync(id, cancellationToken);
        return MapToDto(order);
    }

    public async Task<OrderDto> CreateAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        ValidateItems(request.Items);

        var customer = await _customerRepository.GetByIdAsync(request.CustomerId, cancellationToken)
            ?? throw new DomainException($"Customer {request.CustomerId} does not exist.");

        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var products = await LoadAndValidateProductsAsync(request.Items, cancellationToken);
            var order = BuildOrder(request.Items, customer, products);

            await _orderRepository.AddAsync(order, cancellationToken);
            ApplyStockDecreases(request.Items, products, order.OrderNumber);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            LogOrderCreated(order);
            return MapToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    public async Task<OrderDto> UpdateStatusAsync(
        int id,
        OrderStatus newStatus,
        CancellationToken cancellationToken = default)
    {
        var order = await GetOrderWithDetailsOrThrowAsync(id, cancellationToken);
        var nextStatus = GetNextStatus(order.Status);

        if (nextStatus is null)
        {
            throw new ConflictException($"Order {order.OrderNumber} is {order.Status} and cannot change status.");
        }

        if (newStatus == OrderStatus.Cancelled)
        {
            throw new ConflictException("Orders cannot be cancelled through the status endpoint. Use the cancel endpoint.");
        }

        if (newStatus != nextStatus.Value)
        {
            throw new ConflictException(
                $"Invalid status transition from {order.Status} to {newStatus}. Allowed next status: {nextStatus.Value}.");
        }

        order.Status = newStatus;
        await _orderRepository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Order {OrderNumber} status changed to {Status}.", order.OrderNumber, order.Status);
        return MapToDto(order);
    }

    public async Task<OrderDto> CancelAsync(int id, CancellationToken cancellationToken = default)
    {
        await using var transaction = await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var order = await GetOrderWithDetailsOrThrowAsync(id, cancellationToken);

            if (order.Status is not (OrderStatus.Pending or OrderStatus.Confirmed))
            {
                var message = order.Status == OrderStatus.Cancelled
                    ? $"Order {order.OrderNumber} is already cancelled."
                    : $"Order {order.OrderNumber} is {order.Status} and cannot be cancelled.";
                throw new ConflictException(message);
            }

            foreach (var item in order.Items)
            {
                var product = item.Product;
                product.IncreaseStock(item.Quantity);
                product.StockMovements.Add(new StockMovement
                {
                    ProductId = product.Id,
                    Change = item.Quantity,
                    Reason = StockMovementReasons.OrderCancelled(order.OrderNumber)
                });
            }

            order.Status = OrderStatus.Cancelled;
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation("Order {OrderNumber} cancelled and stock restored.", order.OrderNumber);
            return MapToDto(order);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            throw;
        }
    }

    private async Task<Order> GetOrderWithDetailsOrThrowAsync(int id, CancellationToken cancellationToken)
    {
        return await _orderRepository.GetByIdWithDetailsAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Order), id);
    }

    private static OrderStatus? GetNextStatus(OrderStatus currentStatus)
    {
        return currentStatus switch
        {
            OrderStatus.Pending => OrderStatus.Confirmed,
            OrderStatus.Confirmed => OrderStatus.Shipped,
            OrderStatus.Shipped => OrderStatus.Delivered,
            _ => null
        };
    }

    private static void ValidateItems(IReadOnlyCollection<OrderItemRequest> items)
    {
        if (items is null || items.Count == 0)
        {
            throw new DomainException("An order must contain at least one item.");
        }

        var duplicateProductId = items
            .GroupBy(item => item.ProductId)
            .FirstOrDefault(group => group.Count() > 1)
            ?.Key;

        if (duplicateProductId.HasValue)
        {
            throw new DomainException($"Product {duplicateProductId.Value} appears more than once in the order.");
        }
    }

    private async Task<Dictionary<int, Product>> LoadAndValidateProductsAsync(
        IEnumerable<OrderItemRequest> items,
        CancellationToken cancellationToken)
    {
        var products = new Dictionary<int, Product>();

        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                throw new DomainException("Order item quantity must be greater than zero.");
            }

            var product = await _productRepository.GetByIdWithCategoryAsync(item.ProductId, cancellationToken);

            if (product is null)
            {
                throw new DomainException($"Product {item.ProductId} does not exist.");
            }

            if (!product.IsActive)
            {
                throw new DomainException($"Product {item.ProductId} ('{product.Name}') is inactive and cannot be ordered.");
            }

            if (item.Quantity > product.StockQuantity)
            {
                throw new InsufficientStockException(product.Id, item.Quantity, product.StockQuantity);
            }

            products[item.ProductId] = product;
        }

        return products;
    }

    private static Order BuildOrder(
        IEnumerable<OrderItemRequest> items,
        Customer customer,
        IReadOnlyDictionary<int, Product> products)
    {
        var order = new Order
        {
            OrderNumber = GenerateOrderNumber(),
            CustomerId = customer.Id,
            Customer = customer,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending
        };

        var subtotal = 0m;
        var totalQuantity = 0;

        foreach (var item in items)
        {
            var product = products[item.ProductId];
            order.Items.Add(new OrderItem
            {
                ProductId = product.Id,
                Product = product,
                Quantity = item.Quantity,
                UnitPrice = product.Price
            });

            subtotal += item.Quantity * product.Price;
            totalQuantity += item.Quantity;
        }

        // The service picks a strategy polymorphically, so new discount rules can be added later.
        IDiscountStrategy discountStrategy = totalQuantity >= BulkDiscount.MinimumQuantity
            ? new BulkDiscount()
            : new NoDiscount();
        var discount = discountStrategy.CalculateDiscount(subtotal, totalQuantity);

        order.TotalAmount = Math.Round(subtotal - discount, 2, MidpointRounding.AwayFromZero);
        return order;
    }

    private static void ApplyStockDecreases(
        IEnumerable<OrderItemRequest> items,
        IReadOnlyDictionary<int, Product> products,
        string orderNumber)
    {
        foreach (var item in items)
        {
            var product = products[item.ProductId];
            product.DecreaseStock(item.Quantity);
            product.StockMovements.Add(new StockMovement
            {
                ProductId = product.Id,
                Change = -item.Quantity,
                Reason = StockMovementReasons.OrderCreated(orderNumber)
            });
        }
    }

    private void LogOrderCreated(Order order)
    {
        _logger.LogInformation(
            "Order {OrderNumber} created for customer {CustomerId} with total {TotalAmount}.",
            order.OrderNumber, order.CustomerId, order.TotalAmount);

        foreach (var product in order.Items.Select(item => item.Product).Where(product => product.IsLowStock()))
        {
            _logger.LogWarning(
                "Low stock for product {ProductId} ({Sku}): {Stock} remaining, reorder level {ReorderLevel}.",
                product.Id, product.Sku, product.StockQuantity, product.ReorderLevel);
        }
    }

    private static string GenerateOrderNumber()
    {
        var suffix = Guid.NewGuid().ToString("N")[..OrderNumberSuffixLength].ToUpperInvariant();
        return $"ORD-{DateTime.UtcNow:yyyyMMdd}-{suffix}";
    }

    private static OrderDto MapToDto(Order order)
    {
        return new OrderDto(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            order.Customer.FullName,
            order.OrderDate,
            order.Status,
            order.TotalAmount,
            order.Items.Select(item => new OrderItemDto(
                item.ProductId,
                item.Product.Name,
                item.Product.Sku,
                item.Quantity,
                item.UnitPrice)).ToList());
    }

    private static OrderSummaryDto MapToSummaryDto(Order order)
    {
        return new OrderSummaryDto(
            order.Id,
            order.OrderNumber,
            order.CustomerId,
            order.Customer.FullName,
            order.OrderDate,
            order.Status,
            order.TotalAmount);
    }
}
