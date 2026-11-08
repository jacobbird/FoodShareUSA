using System.Collections.Specialized;
using System.Collections.ObjectModel;
using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public interface ICartService
{
    ReadOnlyObservableCollection<CartItem> Items { get; }

    decimal TotalPrice { get; }

    int ItemCount { get; }

    event EventHandler? Changed;

    void Add(RestaurantMenuItem menuItem, Restaurant restaurant);

    void Remove(CartItem item);

    void Clear();
}
