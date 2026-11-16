namespace FoodShareUSA.Api.Models;

public sealed record GleanerQueueStatus(
    Guid OrderId,
    string Crew,
    int Position,
    int CrewQueueLength,
    bool IsWaiting,
    string OrderStatus);

public static class GleanerCrews
{
    public static readonly IReadOnlyList<string> Names =
    [
        "Gleaner Crew A",
        "Gleaner Crew B",
        "Gleaner Crew C"
    ];

    // The crew is derived from the order id so an order keeps the same crew for its whole life.
    public static string CrewFor(Guid orderId) =>
        Names[(int)(BitConverter.ToUInt32(orderId.ToByteArray(), 0) % (uint)Names.Count)];

    // waitingOrders must be the orders still waiting for pickup, oldest first.
    public static GleanerQueueStatus GetStatus(Order order, IReadOnlyList<Order> waitingOrders)
    {
        var crew = CrewFor(order.Id);
        var crewLine = waitingOrders.Where(waiting => CrewFor(waiting.Id) == crew).ToArray();
        var index = Array.FindIndex(crewLine, waiting => waiting.Id == order.Id);

        return index < 0
            ? new GleanerQueueStatus(order.Id, crew, 0, crewLine.Length, false, order.Status)
            : new GleanerQueueStatus(order.Id, crew, index + 1, crewLine.Length, true, order.Status);
    }
}
