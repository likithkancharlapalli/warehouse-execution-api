using System.Net;
using System.Net.Http.Json;
using WarehouseExecution.Api.Dtos;
using Xunit;

namespace WarehouseExecution.IntegrationTests;

public class FulfillmentEndpointsTests : IClassFixture<WarehouseApiFactory>
{
    private readonly HttpClient _client;

    public FulfillmentEndpointsTests(WarehouseApiFactory factory) => _client = factory.CreateClient();

    private static CreateOrderRequest SampleOrder(string number) => new()
    {
        OrderNumber = number,
        Lines = new List<OrderLineRequest>
        {
            new() { Sku = "SKU-A", Quantity = 2 },
            new() { Sku = "SKU-B", Quantity = 1 }
        }
    };

    [Fact]
    public async Task Full_fulfillment_flow_from_create_to_shipped()
    {
        // Create
        var create = await _client.PostAsJsonAsync("/api/fulfillment-orders", SampleOrder("E2E-1"));
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);
        var order = await create.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.NotNull(order);
        Assert.Equal("Received", order!.Status);

        // Release to floor
        var picking = await _client.PostAsync($"/api/fulfillment-orders/{order.Id}/start-picking", null);
        picking.EnsureSuccessStatusCode();
        order = await picking.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Picking", order!.Status);
        Assert.Equal(2, order.PickTasks.Count);

        // Complete every pick task
        var orderId = order!.Id;
        foreach (var task in order.PickTasks)
        {
            var done = await _client.PostAsync(
                $"/api/fulfillment-orders/{orderId}/pick-tasks/{task.Id}/complete", null);
            done.EnsureSuccessStatusCode();
            order = await done.Content.ReadFromJsonAsync<OrderResponse>();
            Assert.NotNull(order);
        }
        Assert.Equal("Picked", order!.Status);

        // Ship
        var ship = await _client.PostAsync($"/api/fulfillment-orders/{order.Id}/ship", null);
        ship.EnsureSuccessStatusCode();
        order = await ship.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal("Shipped", order!.Status);

        // Read back
        var fetched = await _client.GetFromJsonAsync<OrderResponse>($"/api/fulfillment-orders/{order.Id}");
        Assert.Equal("Shipped", fetched!.Status);
    }

    [Fact]
    public async Task Shipping_before_picking_returns_409_conflict()
    {
        var create = await _client.PostAsJsonAsync("/api/fulfillment-orders", SampleOrder("E2E-2"));
        var order = await create.Content.ReadFromJsonAsync<OrderResponse>();

        var ship = await _client.PostAsync($"/api/fulfillment-orders/{order!.Id}/ship", null);

        Assert.Equal(HttpStatusCode.Conflict, ship.StatusCode);
    }

    [Fact]
    public async Task Getting_an_unknown_order_returns_404()
    {
        var response = await _client.GetAsync($"/api/fulfillment-orders/{Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Creating_an_order_with_no_lines_returns_400()
    {
        var response = await _client.PostAsJsonAsync("/api/fulfillment-orders", new CreateOrderRequest
        {
            OrderNumber = "E2E-EMPTY",
            Lines = new List<OrderLineRequest>()
        });
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Duplicate_order_number_returns_409_conflict()
    {
        await _client.PostAsJsonAsync("/api/fulfillment-orders", SampleOrder("E2E-DUP"));
        var second = await _client.PostAsJsonAsync("/api/fulfillment-orders", SampleOrder("E2E-DUP"));

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Health_endpoint_reports_healthy()
    {
        var response = await _client.GetAsync("/health");
        response.EnsureSuccessStatusCode();
    }
}
