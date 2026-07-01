using Microsoft.AspNetCore.Mvc;
using WarehouseExecution.Api.Dtos;
using WarehouseExecution.Api.Services;

namespace WarehouseExecution.Api.Controllers;

[ApiController]
[Route("api/fulfillment-orders")]
[Produces("application/json")]
public sealed class FulfillmentOrdersController : ControllerBase
{
    private readonly IFulfillmentService _service;

    public FulfillmentOrdersController(IFulfillmentService service) => _service = service;

    /// <summary>Create a fulfillment order in the Received state.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Create(CreateOrderRequest request, CancellationToken cancellationToken)
    {
        var order = await _service.CreateOrderAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = order.Id }, order);
    }

    /// <summary>List all fulfillment orders, newest first.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<OrderResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OrderResponse>>> List(CancellationToken cancellationToken) =>
        Ok(await _service.ListOrdersAsync(cancellationToken));

    /// <summary>Fetch a single fulfillment order by id.</summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<OrderResponse>> GetById(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.GetOrderAsync(id, cancellationToken));

    /// <summary>Release the order to the floor and generate pick tasks.</summary>
    [HttpPost("{id:guid}/start-picking")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> StartPicking(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.StartPickingAsync(id, cancellationToken));

    /// <summary>Mark a pick task complete; the order auto-advances to Picked when all are done.</summary>
    [HttpPost("{id:guid}/pick-tasks/{pickTaskId:guid}/complete")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> CompletePickTask(Guid id, Guid pickTaskId, CancellationToken cancellationToken) =>
        Ok(await _service.CompletePickTaskAsync(id, pickTaskId, cancellationToken));

    /// <summary>Ship a fully picked order.</summary>
    [HttpPost("{id:guid}/ship")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Ship(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.ShipOrderAsync(id, cancellationToken));

    /// <summary>Cancel an order that has not yet shipped.</summary>
    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(typeof(OrderResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderResponse>> Cancel(Guid id, CancellationToken cancellationToken) =>
        Ok(await _service.CancelOrderAsync(id, cancellationToken));
}
