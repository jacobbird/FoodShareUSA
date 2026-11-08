namespace FoodShareUSA.Api.Models;

public sealed record Order
{
    private Order()
    {
    }

    public Order(
        Guid id,
        Guid userId,
        IReadOnlyList<OrderItem> items,
        string status,
        DateTimeOffset createdAt,
        decimal totalPrice,
        Address? pickupAddress = null,
        string paymentStatus = PaymentStatuses.Pending)
    {
        Id = id;
        UserId = userId;
        Items = items;
        Status = status;
        CreatedAt = createdAt;
        TotalPrice = totalPrice;
        PickupAddress = pickupAddress;
        PaymentStatus = paymentStatus;
    }

    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public IReadOnlyList<OrderItem> Items { get; init; } = [];
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
    public decimal TotalPrice { get; init; }
    public Address? PickupAddress { get; init; }
    public string PaymentStatus { get; set; } = PaymentStatuses.Pending;
    public int? CustomerId { get; init; }
}

public static class PaymentStatuses
{
    public const string Pending = "Pending";
    public const string Authorized = "Authorized";
    public const string Failed = "Failed";
}

public sealed record ProcessPaymentRequest(string PaymentMethod = "Stub");

public sealed record PaymentResult(
    Guid PaymentId,
    Guid OrderId,
    string Status,
    string PaymentMethod,
    DateTimeOffset ProcessedAt);

public sealed record CreateOrderRequest(
    Guid UserId,
    IReadOnlyList<CreateOrderItemRequest> Items,
    Address? PickupAddress = null)
{
    public int? CustomerId { get; init; }
}

public sealed record CreateOrderItemRequest(
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity = 1);

public sealed record Address(
    string Street,
    string City,
    string State,
    string PostalCode,
    string? Country = null);

public sealed record OrderItem(
    Guid Id,
    Guid OrderId,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity)
{
    public decimal TotalPrice => UnitPrice * Quantity;
}

public sealed record UpdateOrderStatusRequest(string Status);