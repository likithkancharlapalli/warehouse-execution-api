using WarehouseExecution.Api.Domain;
using WarehouseExecution.Api.Dtos;
using WarehouseExecution.Api.Repositories;

namespace WarehouseExecution.Api.Services;

public sealed class FulfillmentService : IFulfillmentService
{
    private readonly IFulfillmentOrderRepository _repository;
    private readonly TimeProvider _clock;
    private readonly ILogger<FulfillmentService> _logger;

    public FulfillmentService(
        IFulfillmentOrderRepository repository,
        TimeProvider clock,
        ILogger<FulfillmentService> logger)
    {
        _repository = repository;
        _clock = clock;
        _logger = logger;
    }

    public async Task<OrderResponse> CreateOrderAsync(CreateOrderRequest request, CancellationToken cancellationToken = default)
    {
        if (await _repository.OrderNumberExistsAsync(request.OrderNumber, cancellationToken))
        {
            throw new DomainException($"Order number '{request.OrderNumber}' already exists.");
        }

        var lines = request.Lines.Select(l => new OrderLine(l.Sku, l.Quantity));
        var order = new FulfillmentOrder(request.OrderNumber, lines, _clock);

        await _repository.AddAsync(order, cancellationToken);
        await _repository.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Created fulfillment order {OrderNumber} ({OrderId})", order.OrderNumber, order.Id);
        return OrderResponse.From(order);
    }

    public async Task<OrderResponse> GetOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        OrderResponse.From(await LoadAsync(id, cancellationToken));

    public async Task<IReadOnlyList<OrderResponse>> ListOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await _repository.GetAllAsync(cancellationToken);
        return orders.Select(OrderResponse.From).ToList();
    }

    public Task<OrderResponse> StartPickingAsync(Guid id, CancellationToken cancellationToken = default) =>
        MutateAsync(id, order => order.StartPicking(_clock), cancellationToken);

    public Task<OrderResponse> CompletePickTaskAsync(Guid id, Guid pickTaskId, CancellationToken cancellationToken = default) =>
        MutateAsync(id, order => order.CompletePickTask(pickTaskId, _clock), cancellationToken);

    public Task<OrderResponse> ShipOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        MutateAsync(id, order => order.Ship(_clock), cancellationToken);

    public Task<OrderResponse> CancelOrderAsync(Guid id, CancellationToken cancellationToken = default) =>
        MutateAsync(id, order => order.Cancel(_clock), cancellationToken);

    private async Task<OrderResponse> MutateAsync(Guid id, Action<FulfillmentOrder> mutate, CancellationToken cancellationToken)
    {
        var order = await LoadAsync(id, cancellationToken);
        mutate(order);
        await _repository.SaveChangesAsync(cancellationToken);
        return OrderResponse.From(order);
    }

    private async Task<FulfillmentOrder> LoadAsync(Guid id, CancellationToken cancellationToken) =>
        await _repository.GetByIdAsync(id, cancellationToken)
        ?? throw new OrderNotFoundException(id);
}
