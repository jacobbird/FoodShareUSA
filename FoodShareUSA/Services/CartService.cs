using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Text.Json;
using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public sealed class CartService : ICartService
{
    private const string CartStorageKey = "FoodShareUSA.Cart";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ObservableCollection<CartItem> items = [];

    public CartService()
    {
        Items = new ReadOnlyObservableCollection<CartItem>(items);
        Restore();
    }

    public ReadOnlyObservableCollection<CartItem> Items { get; }

    public decimal TotalPrice => items.Sum(item => item.TotalPrice);

    public int ItemCount => items.Sum(item => item.Quantity);

    public event EventHandler? Changed;

    public void Add(RestaurantMenuItem menuItem, Restaurant restaurant)
    {
        var existing = items.FirstOrDefault(item => item.MenuItemId == menuItem.Id);
        if (existing is not null)
        {
            var index = items.IndexOf(existing);
            items[index] = existing with { Quantity = existing.Quantity + 1 };
            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
            return;
        }

        items.Add(new CartItem(
            Guid.NewGuid(),
            restaurant.Id,
            menuItem.Id,
            restaurant.Name,
            menuItem.Name,
            menuItem.Price));
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Remove(CartItem item)
    {
        items.Remove(item);
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        items.Clear();
        Persist();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    private void Persist()
    {
        Preferences.Set(CartStorageKey, JsonSerializer.Serialize(items.ToArray(), JsonOptions));
    }

    private void Restore()
    {
        var storedCart = Preferences.Get(CartStorageKey, string.Empty);
        if (string.IsNullOrWhiteSpace(storedCart))
        {
            return;
        }

        try
        {
            var savedItems = JsonSerializer.Deserialize<List<CartItem>>(storedCart, JsonOptions);
            if (savedItems is not null)
            {
                foreach (var item in savedItems)
                {
                    items.Add(item);
                }
            }
        }
        catch (JsonException)
        {
            Preferences.Remove(CartStorageKey);
        }
    }
}
