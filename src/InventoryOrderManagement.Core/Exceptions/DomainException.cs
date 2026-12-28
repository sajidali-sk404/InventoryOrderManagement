namespace InventoryOrderManagement.Core.Exceptions;

/// <summary>
/// Represents a broken business rule that should be reported to the caller as a 400 response.
/// </summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
