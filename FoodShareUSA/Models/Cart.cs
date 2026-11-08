namespace FoodShareUSA.Models;

public sealed record Cart(
    Guid Id,
    Guid UserId,
    IReadOnlyList<CartItem> Items)
{
    public decimal TotalPrice => Items.Sum(item => item.TotalPrice);

    public int ItemCount => Items.Sum(item => item.Quantity);
}
