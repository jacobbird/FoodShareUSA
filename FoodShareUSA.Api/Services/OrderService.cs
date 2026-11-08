using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Repositories;

namespace FoodShareUSA.Api.Services;

public sealed class OrderService(IOrderRepository repository) : IOrderService
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        repository.GetByIdAsync(id, cancellationToken);

    public Task<IReadOnlyList<Order>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default) =>
        repository.GetByUserIdAsync(userId, cancellationToken);

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        Validate(order);
        return await repository.CreateAsync(order, cancellationToken);
    }

    public Task<Order?> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(status))
        {
            throw new OrderValidationException("Order status is required.");
        }

        return repository.UpdateStatusAsync(id, status.Trim(), cancellationToken);
    }

    public Task<Order?> UpdatePaymentStatusAsync(
        Guid id,
        string paymentStatus,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(paymentStatus))
        {
            throw new OrderValidationException("Payment status is required.");
        }

        return repository.UpdatePaymentStatusAsync(id, paymentStatus.Trim(), cancellationToken);
    }

    private static void Validate(Order order)
    {
        if (order.Id == Guid.Empty)
        {
            throw new OrderValidationException("Order ID is required.");
        }

        if (order.Items is null || order.Items.Count == 0)
        {
            throw new OrderValidationException("At least one order item is required.");
        }

        if (order.Items.Any(item => item.Quantity <= 0 || item.UnitPrice < 0))
        {
            throw new OrderValidationException(
                "Order item quantity must be greater than zero and price cannot be negative.");
        }

        var calculatedTotal = order.Items.Sum(item => item.TotalPrice);
        if (order.TotalPrice != calculatedTotal)
        {
            throw new OrderValidationException(
                $"Order total {order.TotalPrice:0.00} does not match item total {calculatedTotal:0.00}.");
        }
    }
}
