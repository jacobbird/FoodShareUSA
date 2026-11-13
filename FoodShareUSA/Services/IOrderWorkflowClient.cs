using FoodShareUSA.Models;

namespace FoodShareUSA.Services;

public interface IOrderWorkflowClient
{
    Task<DriverQueueDto> GetDriverQueueAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyList<OrderWorkflowDto>> GetRestaurantQueueAsync(CancellationToken cancellationToken = default);

    Task RespondToDriverOfferAsync(Guid orderId, bool accept, CancellationToken cancellationToken = default);

    Task UpdateRestaurantOrderStatusAsync(Guid orderId, string status, CancellationToken cancellationToken = default);

    Task CheckInDriverAsync(double latitude, double longitude, CancellationToken cancellationToken = default);

    Task OpenRouteAsync(OrderWorkflowDto order);
}
