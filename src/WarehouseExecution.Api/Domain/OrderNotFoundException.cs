namespace WarehouseExecution.Api.Domain;

/// <summary>Thrown when an order id cannot be resolved. Mapped to HTTP 404.</summary>
public sealed class OrderNotFoundException : Exception
{
    public OrderNotFoundException(Guid id) : base($"Fulfillment order {id} was not found.")
    {
    }
}
