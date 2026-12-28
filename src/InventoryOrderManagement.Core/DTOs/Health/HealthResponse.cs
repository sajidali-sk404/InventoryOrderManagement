namespace InventoryOrderManagement.Core.DTOs.Health;

/// <summary>
/// Represents the health status of the API.
/// </summary>
public sealed record HealthResponse(string Status, DateTime TimestampUtc);
