using System.ComponentModel;

namespace FoodShareUSA.Models;

public sealed record MenuItem(
    Guid Id,
    string Name,
    string Description,
    decimal Price,
    bool IsAvailable,
    string Category = "Non-Food") : INotifyPropertyChanged
{
    private int cartQuantity;

    public bool IsBananaBox => string.Equals(Name, "Banana Box", StringComparison.OrdinalIgnoreCase);

    public bool ShowBakeryQuantityControls =>
        string.Equals(Category, "Bakery", StringComparison.OrdinalIgnoreCase);

    public int CartQuantity
    {
        get => cartQuantity;
        set
        {
            if (cartQuantity == value)
            {
                return;
            }

    public string CartQuantityLabel => IsBananaBox
        ? $"Banana Boxes: {CartQuantity}"
        : $"Quantity: {CartQuantity}";

            cartQuantity = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantity)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartQuantityLabel)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}
