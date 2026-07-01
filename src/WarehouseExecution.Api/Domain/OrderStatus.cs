namespace WarehouseExecution.Api.Domain;

/// <summary>
/// Lifecycle of a fulfillment order as it moves through the warehouse.
/// </summary>
public enum OrderStatus
{
    Received,
    Picking,
    Picked,
    Shipped,
    Cancelled
}
