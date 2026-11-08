using FoodShareUSA.Api.Models;

namespace FoodShareUSA.Api.Services;

public interface IOrderService
{
    Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default);

    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Order>> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    Task<Order?> UpdateStatusAsync(Guid id, string status, CancellationToken cancellationToken = default);

    Task<Order?> UpdatePaymentStatusAsync(Guid id, string paymentStatus, CancellationToken cancellationToken = default);
}
