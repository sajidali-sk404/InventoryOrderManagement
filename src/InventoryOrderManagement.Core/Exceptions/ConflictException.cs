namespace InventoryOrderManagement.Core.Exceptions;

/// <summary>
/// Thrown when an operation conflicts with existing data or the current state. Mapped to HTTP 409.
/// </summary>
public class ConflictException : Exception
{
    public ConflictException(string message) : base(message)
    {
    }
}
