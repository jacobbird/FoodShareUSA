namespace FoodShareUSA.Models;

public sealed record CartItem(
    Guid Id,
    Guid RestaurantId,
    Guid MenuItemId,
    string RestaurantName,
    string Name,
    decimal UnitPrice,
    int Quantity = 1,
    decimal UnitWeight = 40m)
{
    public decimal TotalPrice => UnitPrice * Quantity;

    public decimal TotalWeight => UnitWeight * Quantity;

    public string WeightLabel => $"Weight: {UnitWeight:0.##} lbs each | Total: {TotalWeight:0.##} lbs";

    public string QuantityLabel => string.Equals(Name, "Banana Box", StringComparison.OrdinalIgnoreCase)
        ? $"Banana Boxes: {Quantity}"
        : $"Quantity: {Quantity} units";
}
