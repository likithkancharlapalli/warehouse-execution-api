namespace WarehouseExecution.Api.Domain;

/// <summary>
/// Thrown when an operation violates a warehouse business rule
/// (for example, shipping an order that has not been fully picked).
/// Mapped to HTTP 409 Conflict at the API boundary.
/// </summary>
public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
