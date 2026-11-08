using FoodShareUSA.Api.Models;
using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Orders")
        ?? "Data Source=foodshareusa.db"));
builder.Services.AddScoped<OrderStore>();
builder.Services.AddSingleton<PaymentStore>();
var app = builder.Build();

await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
}

app.MapGet("/", () => Results.Ok(new { service = "FoodShareUSA API" }));

app.MapGet("/api/orders/{id:guid}", async (Guid id, OrderStore store, CancellationToken cancellationToken) =>
{
    var order = await store.GetAsync(id, cancellationToken);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.MapPost("/api/orders", async (CreateOrderRequest request, OrderStore store, CancellationToken cancellationToken) =>
{
    if ((!request.CustomerId.HasValue && request.UserId == Guid.Empty)
        || request.Items is null
        || request.Items.Count == 0)
    {
        return Results.BadRequest(new { error = "CustomerId or UserId and at least one order item are required." });
    }

    if (request.Items.Any(item => item.Quantity <= 0 || item.UnitPrice < 0))
    {
        return Results.BadRequest(new { error = "Order item quantity must be greater than zero and price cannot be negative." });
    }

    var orderId = Guid.NewGuid();
    var items = request.Items
        .Select(item => new OrderItem(
            Guid.NewGuid(),
            orderId,
            item.RestaurantId,
            item.MenuItemId,
            string.IsNullOrWhiteSpace(item.RestaurantName) ? "FoodShareUSA" : item.RestaurantName,
            item.Name,
            item.UnitPrice,
            item.Quantity))
        .ToArray();

    var order = new Order(
        orderId,
        request.UserId == Guid.Empty ? Guid.Empty : request.UserId,
        items,
        "Created",
        DateTimeOffset.UtcNow,
        items.Sum(item => item.TotalPrice),
        request.PickupAddress,
        PaymentStatuses.Pending);

    order = order with { CustomerId = request.CustomerId };

    await store.AddAsync(order, cancellationToken);
    var location = $"/api/orders/{order.Id}";
    return Results.Created(location, order);
});

app.MapPost("/api/orders/{id:guid}/payment", async (
    Guid id,
    ProcessPaymentRequest? request,
    HttpRequest httpRequest,
    OrderStore orderStore,
    PaymentStore paymentStore,
    CancellationToken cancellationToken) =>
{
    if (!httpRequest.Headers.TryGetValue("Idempotency-Key", out var keyValues)
        || string.IsNullOrWhiteSpace(keyValues.FirstOrDefault()))
    {
        return Results.BadRequest(new { error = "The Idempotency-Key header is required." });
    }

    var order = await orderStore.GetAsync(id, cancellationToken);
    if (order is null)
    {
        return Results.NotFound();
    }

    var idempotencyKey = keyValues.First()!;
    if (paymentStore.TryGet(idempotencyKey, out var existingPayment))
    {
        return Results.Ok(existingPayment);
    }

    if (!string.Equals(request?.PaymentMethod ?? "Stub", "Stub", StringComparison.OrdinalIgnoreCase))
    {
        return Results.BadRequest(new { error = "Only the Stub payment method is supported." });
    }

    var payment = paymentStore.GetOrAdd(
        idempotencyKey,
        () => new PaymentResult(
            Guid.NewGuid(),
            order.Id,
            PaymentStatuses.Authorized,
            "Stub",
            DateTimeOffset.UtcNow));

    await orderStore.UpdatePaymentStatusAsync(order.Id, payment.Status, cancellationToken);
    return Results.Ok(payment);
});

app.MapGet("/api/users/{userId:guid}/orders", async (Guid userId, OrderStore store, CancellationToken cancellationToken) =>
    Results.Ok(await store.GetForUserAsync(userId, cancellationToken)));

app.MapPut("/api/orders/{id:guid}/status", async (Guid id, UpdateOrderStatusRequest request, OrderStore store, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(request.Status))
    {
        return Results.BadRequest(new { error = "Status is required." });
    }

    var order = await store.UpdateStatusAsync(id, request.Status.Trim(), cancellationToken);
    return order is null ? Results.NotFound() : Results.Ok(order);
});

app.Run();

public partial class Program;
