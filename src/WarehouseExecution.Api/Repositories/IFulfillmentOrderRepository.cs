using WarehouseExecution.Api.Domain;

namespace WarehouseExecution.Api.Repositories;

/// <summary>
/// Persistence abstraction for the <see cref="FulfillmentOrder"/> aggregate.
/// Keeps the service layer free of any EF Core / storage concerns (DIP).
/// </summary>
public interface IFulfillmentOrderRepository
{
    Task<FulfillmentOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<FulfillmentOrder>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<bool> OrderNumberExistsAsync(string orderNumber, CancellationToken cancellationToken = default);

    Task AddAsync(FulfillmentOrder order, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
