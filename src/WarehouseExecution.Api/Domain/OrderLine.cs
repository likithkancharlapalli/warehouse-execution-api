namespace WarehouseExecution.Api.Domain;

/// <summary>
/// A single SKU + quantity requested on a fulfillment order.
/// </summary>
public sealed class OrderLine
{
    public int Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public int Quantity { get; private set; }

    private OrderLine() { } // EF Core

    public OrderLine(string sku, int quantity)
    {
        if (string.IsNullOrWhiteSpace(sku))
        {
            throw new DomainException("Order line SKU is required.");
        }

        if (quantity <= 0)
        {
            throw new DomainException($"Order line quantity for SKU '{sku}' must be greater than zero.");
        }

        Sku = sku.Trim();
        Quantity = quantity;
    }
}
