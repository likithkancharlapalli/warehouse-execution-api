namespace WarehouseExecution.Api.Domain;

/// <summary>
/// A unit of work dispatched to the floor: pick N of a SKU from a bin location.
/// One pick task is generated per order line when picking starts.
/// </summary>
public sealed class PickTask
{
    public Guid Id { get; private set; }
    public string Sku { get; private set; } = string.Empty;
    public int Quantity { get; private set; }
    public string Location { get; private set; } = string.Empty;
    public PickTaskStatus Status { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }

    private PickTask() { } // EF Core

    public PickTask(string sku, int quantity, string location)
    {
        Id = Guid.NewGuid();
        Sku = sku;
        Quantity = quantity;
        Location = location;
        Status = PickTaskStatus.Pending;
    }

    public void Complete(TimeProvider clock)
    {
        if (Status == PickTaskStatus.Completed)
        {
            throw new DomainException($"Pick task {Id} is already completed.");
        }

        Status = PickTaskStatus.Completed;
        CompletedAt = clock.GetUtcNow();
    }
}
