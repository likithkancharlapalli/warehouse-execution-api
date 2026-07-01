using System.ComponentModel.DataAnnotations;

namespace WarehouseExecution.Api.Dtos;

public sealed record CreateOrderRequest
{
    [Required]
    [MaxLength(64)]
    public string OrderNumber { get; init; } = string.Empty;

    [Required]
    [MinLength(1, ErrorMessage = "An order must contain at least one line.")]
    public List<OrderLineRequest> Lines { get; init; } = new();
}

public sealed record OrderLineRequest
{
    [Required]
    [MaxLength(64)]
    public string Sku { get; init; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Quantity must be greater than zero.")]
    public int Quantity { get; init; }
}
