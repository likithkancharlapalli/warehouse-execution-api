using WarehouseExecution.Api.Dtos;

namespace WarehouseExecution.Api.Services;

/// <summary>
/// Application service that orchestrates the fulfillment workflow. Coordinates
/// the domain aggregate and persistence; contains no storage-specific code.
/// </summary>
public interface IFulfillmentService
{
    Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default);

    Task<OrderResponse> GetOrderAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderResponse>> ListOrdersAsync(CancellationToken cancellationToken = default);

    Task<OrderResponse> StartPickingAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderResponse> CompletePickTaskAsync(Guid id, Guid pickTaskId, CancellationToken cancellationToken = default);

    Task<OrderResponse> ShipOrderAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderResponse> CancelOrderAsync(Guid id, CancellationToken cancellationToken = default);
}
