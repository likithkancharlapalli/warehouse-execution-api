using WarehouseExecution.Api.Domain;

namespace WarehouseExecution.Api.Dtos;

public sealed record OrderResponse
{
    public Guid Id { get; init; }
    public string OrderNumber { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public IReadOnlyList<OrderLineResponse> Lines { get; init; } = Array.Empty<OrderLineResponse>();
    public IReadOnlyList<PickTaskResponse> PickTasks { get; init; } = Array.Empty<PickTaskResponse>();

    public static OrderResponse From(FulfillmentOrder order) => new()
    {
        Id = order.Id,
        OrderNumber = order.OrderNumber,
        Status = order.Status.ToString(),
        CreatedAt = order.CreatedAt,
        UpdatedAt = order.UpdatedAt,
        Lines = order.Lines
            .Select(l => new OrderLineResponse { Sku = l.Sku, Quantity = l.Quantity })
            .ToList(),
        PickTasks = order.PickTasks
            .Select(t => new PickTaskResponse
            {
                Id = t.Id,
                Sku = t.Sku,
                Quantity = t.Quantity,
                Location = t.Location,
                Status = t.Status.ToString(),
                CompletedAt = t.CompletedAt
            })
            .ToList()
    };
}

public sealed record OrderLineResponse
{
    public string Sku { get; init; } = string.Empty;
    public int Quantity { get; init; }
}

public sealed record PickTaskResponse
{
    public Guid Id { get; init; }
    public string Sku { get; init; } = string.Empty;
    public int Quantity { get; init; }
    public string Location { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public DateTimeOffset? CompletedAt { get; init; }
}
