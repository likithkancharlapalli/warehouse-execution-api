using Microsoft.EntityFrameworkCore;
using WarehouseExecution.Api.Data;
using WarehouseExecution.Api.Domain;

namespace WarehouseExecution.Api.Repositories;

public sealed class FulfillmentOrderRepository : IFulfillmentOrderRepository
{
    private readonly WarehouseDbContext _db;

    public FulfillmentOrderRepository(WarehouseDbContext db) => _db = db;

    public Task<FulfillmentOrder?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _db.FulfillmentOrders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<FulfillmentOrder>> GetAllAsync(CancellationToken cancellationToken = default) =>
        await _db.FulfillmentOrders
            .OrderByDescending(o => o.CreatedAt)
            .ToListAsync(cancellationToken);

    public Task<bool> OrderNumberExistsAsync(string orderNumber, CancellationToken cancellationToken = default) =>
        _db.FulfillmentOrders.AnyAsync(o => o.OrderNumber == orderNumber, cancellationToken);

    public async Task AddAsync(FulfillmentOrder order, CancellationToken cancellationToken = default) =>
        await _db.FulfillmentOrders.AddAsync(order, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _db.SaveChangesAsync(cancellationToken);
}
