using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using WarehouseExecution.Api.Domain;
using WarehouseExecution.Api.Dtos;
using WarehouseExecution.Api.Repositories;
using WarehouseExecution.Api.Services;
using Xunit;

namespace WarehouseExecution.UnitTests;

public class FulfillmentServiceTests
{
    private readonly Mock<IFulfillmentOrderRepository> _repository = new(MockBehavior.Strict);
    private readonly FulfillmentService _service;

    public FulfillmentServiceTests()
    {
        _service = new FulfillmentService(
            _repository.Object,
            TimeProvider.System,
            NullLogger<FulfillmentService>.Instance);
    }

    private static CreateOrderRequest ValidRequest() => new()
    {
        OrderNumber = "ORD-2002",
        Lines = new List<OrderLineRequest>
        {
            new() { Sku = "SKU-A", Quantity = 3 }
        }
    };

    [Fact]
    public async Task CreateOrderAsync_persists_order_and_returns_response()
    {
        _repository.Setup(r => r.OrderNumberExistsAsync("ORD-2002", It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        _repository.Setup(r => r.AddAsync(It.IsAny<FulfillmentOrder>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _repository.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var response = await _service.CreateOrderAsync(ValidRequest());

        Assert.Equal("ORD-2002", response.OrderNumber);
        Assert.Equal(nameof(OrderStatus.Received), response.Status);
        Assert.Single(response.Lines);
        _repository.Verify(r => r.AddAsync(It.IsAny<FulfillmentOrder>(), It.IsAny<CancellationToken>()), Times.Once);
        _repository.Verify(r => r.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task CreateOrderAsync_rejects_duplicate_order_number()
    {
        _repository.Setup(r => r.OrderNumberExistsAsync("ORD-2002", It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);

        await Assert.ThrowsAsync<DomainException>(() => _service.CreateOrderAsync(ValidRequest()));

        _repository.Verify(r => r.AddAsync(It.IsAny<FulfillmentOrder>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ShipOrderAsync_when_order_missing_throws_OrderNotFound()
    {
        var id = Guid.NewGuid();
        _repository.Setup(r => r.GetByIdAsync(id, It.IsAny<CancellationToken>()))
            .ReturnsAsync((FulfillmentOrder?)null);

        await Assert.ThrowsAsync<OrderNotFoundException>(() => _service.ShipOrderAsync(id));
    }
}
