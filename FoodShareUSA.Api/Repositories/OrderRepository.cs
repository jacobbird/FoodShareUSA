using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Repositories;

public sealed class OrderRepository(AppDbContext dbContext) : IOrderRepository
{
    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await dbContext.Orders
            .AsNoTracking()
            .SingleOrDefaultAsync(order => order.Id == id, cancellationToken);

        return entity is null ? null : await ToModelAsync(entity, cancellationToken);
    }

    public async Task<IReadOnlyList<Order>> GetByUserIdAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var entities = await dbContext.Orders
            .AsNoTracking()
            .Where(order => order.UserId == userId)
            .ToArrayAsync(cancellationToken);

        entities = entities
            .OrderByDescending(order => order.CreatedAt)
            .ToArray();

        var orders = new List<Order>(entities.Length);
        foreach (var entity in entities)
        {
            orders.Add(await ToModelAsync(entity, cancellationToken));
        }

        return orders;
    }

    public async Task<Order> CreateAsync(Order order, CancellationToken cancellationToken = default)
    {
        dbContext.Orders.Add(order);
        dbContext.OrderItems.AddRange(order.Items);
        await dbContext.SaveChangesAsync(cancellationToken);
        return order;
    }

    public async Task<Order?> UpdateStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.Status, status),
                cancellationToken);

        return updated == 0 ? null : await GetByIdAsync(id, cancellationToken);
    }

    public async Task<Order?> UpdatePaymentStatusAsync(
        Guid id,
        string paymentStatus,
        CancellationToken cancellationToken = default)
    {
        var updated = await dbContext.Orders
            .Where(order => order.Id == id)
            .ExecuteUpdateAsync(
                setters => setters.SetProperty(order => order.PaymentStatus, paymentStatus),
                cancellationToken);

        return updated == 0 ? null : await GetByIdAsync(id, cancellationToken);
    }

    private async Task<Order> ToModelAsync(Order entity, CancellationToken cancellationToken)
    {
        var items = await dbContext.OrderItems
            .AsNoTracking()
            .Where(item => item.OrderId == entity.Id)
            .ToArrayAsync(cancellationToken);

        return entity with { Items = items };
    }
}
