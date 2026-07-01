using WarehouseExecution.Api.Domain;
using Xunit;

namespace WarehouseExecution.UnitTests;

public class FulfillmentOrderTests
{
    private static readonly TimeProvider Clock = TimeProvider.System;

    private static FulfillmentOrder NewOrder(params (string sku, int qty)[] lines)
    {
        var orderLines = lines.Length == 0
            ? new[] { new OrderLine("SKU-1", 1) }
            : lines.Select(l => new OrderLine(l.sku, l.qty)).ToArray();
        return new FulfillmentOrder("ORD-1001", orderLines, Clock);
    }

    [Fact]
    public void New_order_starts_in_Received_status()
    {
        var order = NewOrder();
        Assert.Equal(OrderStatus.Received, order.Status);
    }

    [Fact]
    public void Creating_an_order_with_no_lines_throws()
    {
        var ex = Assert.Throws<DomainException>(() =>
            new FulfillmentOrder("ORD-1", Array.Empty<OrderLine>(), Clock));
        Assert.Contains("at least one order line", ex.Message);
    }

    [Fact]
    public void StartPicking_generates_one_pick_task_per_line_and_moves_to_Picking()
    {
        var order = NewOrder(("SKU-A", 2), ("SKU-B", 5));

        order.StartPicking(Clock);

        Assert.Equal(OrderStatus.Picking, order.Status);
        Assert.Equal(2, order.PickTasks.Count);
        Assert.All(order.PickTasks, t => Assert.Equal(PickTaskStatus.Pending, t.Status));
    }

    [Fact]
    public void StartPicking_when_not_Received_throws()
    {
        var order = NewOrder();
        order.StartPicking(Clock);

        var ex = Assert.Throws<DomainException>(() => order.StartPicking(Clock));
        Assert.Contains("expected status Received", ex.Message);
    }

    [Fact]
    public void Completing_all_pick_tasks_advances_order_to_Picked()
    {
        var order = NewOrder(("SKU-A", 1), ("SKU-B", 1));
        order.StartPicking(Clock);

        foreach (var task in order.PickTasks.ToList())
        {
            order.CompletePickTask(task.Id, Clock);
        }

        Assert.Equal(OrderStatus.Picked, order.Status);
        Assert.All(order.PickTasks, t => Assert.NotNull(t.CompletedAt));
    }

    [Fact]
    public void Order_stays_in_Picking_until_every_task_is_done()
    {
        var order = NewOrder(("SKU-A", 1), ("SKU-B", 1));
        order.StartPicking(Clock);

        order.CompletePickTask(order.PickTasks[0].Id, Clock);

        Assert.Equal(OrderStatus.Picking, order.Status);
    }

    [Fact]
    public void Ship_before_fully_picked_throws()
    {
        var order = NewOrder();
        order.StartPicking(Clock);

        var ex = Assert.Throws<DomainException>(() => order.Ship(Clock));
        Assert.Contains("expected status Picked", ex.Message);
    }

    [Fact]
    public void Ship_when_Picked_sets_Shipped()
    {
        var order = NewOrder();
        order.StartPicking(Clock);
        order.CompletePickTask(order.PickTasks[0].Id, Clock);

        order.Ship(Clock);

        Assert.Equal(OrderStatus.Shipped, order.Status);
    }

    [Fact]
    public void Cancel_after_shipped_throws()
    {
        var order = NewOrder();
        order.StartPicking(Clock);
        order.CompletePickTask(order.PickTasks[0].Id, Clock);
        order.Ship(Clock);

        var ex = Assert.Throws<DomainException>(() => order.Cancel(Clock));
        Assert.Contains("already shipped", ex.Message);
    }

    [Fact]
    public void Cancel_before_shipping_is_allowed()
    {
        var order = NewOrder();
        order.Cancel(Clock);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }
}
