namespace WarehouseExecution.Api.Domain;

/// <summary>
/// Aggregate root for a warehouse fulfillment order. Owns its order lines and
/// pick tasks and enforces valid state transitions so invalid warehouse
/// operations are impossible regardless of which caller invokes them.
/// </summary>
public sealed class FulfillmentOrder
{
    private readonly List<OrderLine> _lines = new();
    private readonly List<PickTask> _pickTasks = new();

    public Guid Id { get; private set; }
    public string OrderNumber { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    /// <summary>Optimistic-concurrency token; guards against lost updates under concurrent writes.</summary>
    public int Version { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;
    public IReadOnlyList<PickTask> PickTasks => _pickTasks;

    private FulfillmentOrder() { } // EF Core

    public FulfillmentOrder(string orderNumber, IEnumerable<OrderLine> lines, TimeProvider clock)
    {
        if (string.IsNullOrWhiteSpace(orderNumber))
        {
            throw new DomainException("Order number is required.");
        }

        var materialized = lines?.ToList() ?? new List<OrderLine>();
        if (materialized.Count == 0)
        {
            throw new DomainException("A fulfillment order must contain at least one order line.");
        }

        Id = Guid.NewGuid();
        OrderNumber = orderNumber.Trim();
        _lines.AddRange(materialized);
        Status = OrderStatus.Received;
        CreatedAt = clock.GetUtcNow();
        UpdatedAt = CreatedAt;
    }

    /// <summary>
    /// Releases the order to the floor: generates one pick task per line.
    /// Valid only from <see cref="OrderStatus.Received"/>.
    /// </summary>
    public void StartPicking(TimeProvider clock)
    {
        RequireStatus(OrderStatus.Received, "start picking");

        foreach (var line in _lines)
        {
            _pickTasks.Add(new PickTask(line.Sku, line.Quantity, AssignBin(line.Sku)));
        }

        Status = OrderStatus.Picking;
        Touch(clock);
    }

    /// <summary>
    /// Completes a single pick task. When every task is done the order
    /// automatically advances to <see cref="OrderStatus.Picked"/>.
    /// </summary>
    public void CompletePickTask(Guid pickTaskId, TimeProvider clock)
    {
        RequireStatus(OrderStatus.Picking, "complete a pick task");

        var task = _pickTasks.SingleOrDefault(t => t.Id == pickTaskId)
                   ?? throw new DomainException($"Pick task {pickTaskId} does not belong to order {OrderNumber}.");

        task.Complete(clock);

        if (_pickTasks.All(t => t.Status == PickTaskStatus.Completed))
        {
            Status = OrderStatus.Picked;
        }

        Touch(clock);
    }

    /// <summary>Ships a fully picked order. Valid only from <see cref="OrderStatus.Picked"/>.</summary>
    public void Ship(TimeProvider clock)
    {
        RequireStatus(OrderStatus.Picked, "ship");
        Status = OrderStatus.Shipped;
        Touch(clock);
    }

    /// <summary>Cancels an order at any point before it has shipped.</summary>
    public void Cancel(TimeProvider clock)
    {
        if (Status == OrderStatus.Shipped)
        {
            throw new DomainException($"Order {OrderNumber} has already shipped and cannot be cancelled.");
        }

        if (Status == OrderStatus.Cancelled)
        {
            throw new DomainException($"Order {OrderNumber} is already cancelled.");
        }

        Status = OrderStatus.Cancelled;
        Touch(clock);
    }

    private void RequireStatus(OrderStatus expected, string action)
    {
        if (Status != expected)
        {
            throw new DomainException(
                $"Cannot {action} order {OrderNumber}: expected status {expected} but was {Status}.");
        }
    }

    private void Touch(TimeProvider clock)
    {
        UpdatedAt = clock.GetUtcNow();
        Version++;
    }

    // Deterministic placeholder for a slotting/bin-assignment service.
    private static string AssignBin(string sku) => $"BIN-{Math.Abs(sku.GetHashCode()) % 1000:D3}";
}
