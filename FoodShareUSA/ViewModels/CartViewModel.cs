using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class CartViewModel : INotifyPropertyChanged
{
    private readonly ICartService cartService;

    public CartViewModel(ICartService cartService)
    {
        this.cartService = cartService;
        RemoveCommand = new Command<CartItem?>(Remove);
        CheckoutCommand = new Command(async () => await CheckoutAsync());
        cartService.Changed += (_, _) => NotifyCartChanged();
    }

    public ReadOnlyObservableCollection<CartItem> Items => cartService.Items;

    public string Title => "Your Cart";

    public string Description => "Review the food you have selected for pickup.";

    public decimal TotalPrice => cartService.TotalPrice;

    public int ItemCount => cartService.ItemCount;

    public bool IsEmpty => Items.Count == 0;

    public ICommand RemoveCommand { get; }

    public ICommand CheckoutCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Remove(CartItem? item)
    {
        if (item is not null)
        {
            cartService.Remove(item);
        }
    }

    private static Task CheckoutAsync()
    {
        return Shell.Current.GoToAsync("Checkout");
    }

    private void NotifyCartChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TotalPrice)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(ItemCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsEmpty)));
    }
}