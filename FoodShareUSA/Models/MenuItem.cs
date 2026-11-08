namespace FoodShareUSA.Models;

public sealed record MenuItem(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    bool IsAvailable);
