namespace InventoryOrderManagement.Core.Exceptions;

public class InsufficientStockException : DomainException
{
    public InsufficientStockException(int productId, int requested, int available)
        : base($"Insufficient stock for product {productId}: requested {requested}, available {available}.")
    {
        ProductId = productId;
        Requested = requested;
        Available = available;
    }

    public int ProductId { get; }

    public int Requested { get; }

    public int Available { get; }
}
