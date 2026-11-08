namespace FoodShareUSA.Models;

public sealed record CartItem(
    Guid Id,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity = 1)
{
    public decimal TotalPrice => UnitPrice * Quantity;
}
