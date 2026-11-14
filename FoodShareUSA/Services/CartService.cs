using System.Collections.ObjectModel;
using System.Text.Json;
using FoodShareUSA.Models;
using Microsoft.Data.Sqlite;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public sealed class CartService : ICartService
{
    private const string CartStorageKey = "FoodShareUSA.Cart";
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly ObservableCollection<CartItem> items = [];
    private readonly string connectionString;
    private readonly object syncRoot = new();

    public CartService()
    {
        Items = new ReadOnlyObservableCollection<CartItem>(items);
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(FileSystem.AppDataDirectory, "foodshareusa-cart.db")
        }.ToString();

        InitializeDatabase();
        Restore();
    }

    public ReadOnlyObservableCollection<CartItem> Items { get; }

    public decimal TotalPrice => items.Sum(item => item.TotalPrice);

    public int ItemCount => items.Sum(item => item.Quantity);

    public event EventHandler? Changed;

    public void Add(RestaurantMenuItem menuItem, Restaurant restaurant)
    {
        lock (syncRoot)
        {
            var existing = items.FirstOrDefault(item => item.MenuItemId == menuItem.Id);
            if (existing is not null)
            {
                var index = items.IndexOf(existing);
                items[index] = existing with { Quantity = existing.Quantity + 1 };
            }
            else
            {
                items.Add(new CartItem(
                    Guid.NewGuid(),
                    restaurant.Id,
                    menuItem.Id,
                    restaurant.Name,
                    menuItem.Name,
                    menuItem.Price));
            }

            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public bool TryAddBananaBox(RestaurantMenuItem menuItem, Restaurant restaurant, int maximumQuantity)
    {
        if (!menuItem.IsBananaBox || maximumQuantity < 1)
        {
            return false;
        }

        lock (syncRoot)
        {
            var existing = items.FirstOrDefault(item => item.MenuItemId == menuItem.Id);
            if (existing?.Quantity >= maximumQuantity)
            {
                return false;
            }

            if (existing is null)
            {
                items.Add(new CartItem(Guid.NewGuid(), restaurant.Id, menuItem.Id, restaurant.Name, menuItem.Name, menuItem.Price));
            }
            else
            {
                var index = items.IndexOf(existing);
                items[index] = existing with { Quantity = existing.Quantity + 1 };
            }

            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
            return true;
        }
    }

    public void Remove(CartItem item)
    {
        lock (syncRoot)
        {
            items.Remove(item);
            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void IncreaseQuantity(CartItem item)
    {
        lock (syncRoot)
        {
            var index = items.IndexOf(item);
            if (index < 0)
            {
                return;
            }

            if (string.Equals(items[index].Name, "Banana Box", StringComparison.OrdinalIgnoreCase)
                && items[index].Quantity >= 100)
            {
                return;
            }

            items[index] = items[index] with { Quantity = items[index].Quantity + 1 };
            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void DecreaseQuantity(CartItem item)
    {
        lock (syncRoot)
        {
            var index = items.IndexOf(item);
            if (index < 0)
            {
                return;
            }

            if (items[index].Quantity <= 1)
            {
                items.RemoveAt(index);
            }
            else
            {
                items[index] = items[index] with { Quantity = items[index].Quantity - 1 };
            }

            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public void Clear()
    {
        lock (syncRoot)
        {
            items.Clear();
            Persist();
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void Persist()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM CartItems;";
            delete.ExecuteNonQuery();
        }

        foreach (var item in items)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO CartItems (Id, RestaurantId, MenuItemId, RestaurantName, Name, UnitPrice, Quantity)
                VALUES ($id, $restaurantId, $menuItemId, $restaurantName, $name, $unitPrice, $quantity);
                """;
            insert.Parameters.AddWithValue("$id", item.Id.ToString());
            insert.Parameters.AddWithValue("$restaurantId", item.RestaurantId.ToString());
            insert.Parameters.AddWithValue("$menuItemId", item.MenuItemId.ToString());
            insert.Parameters.AddWithValue("$restaurantName", item.RestaurantName);
            insert.Parameters.AddWithValue("$name", item.Name);
            insert.Parameters.AddWithValue("$unitPrice", item.UnitPrice);
            insert.Parameters.AddWithValue("$quantity", item.Quantity);
            insert.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private void Restore()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT Id, RestaurantId, MenuItemId, RestaurantName, Name, UnitPrice, Quantity FROM CartItems ORDER BY rowid;";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                items.Add(new CartItem(
                    Guid.Parse(reader.GetString(0)),
                    Guid.Parse(reader.GetString(1)),
                    Guid.Parse(reader.GetString(2)),
                    reader.GetString(3),
                    reader.GetString(4),
                    reader.GetDecimal(5),
                    reader.GetInt32(6)));
            }
        }

        if (items.Count == 0)
        {
            MigratePreferencesCart();
        }
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS CartItems (
                Id TEXT NOT NULL PRIMARY KEY,
                RestaurantId TEXT NOT NULL,
                MenuItemId TEXT NOT NULL,
                RestaurantName TEXT NOT NULL,
                Name TEXT NOT NULL,
                UnitPrice TEXT NOT NULL,
                Quantity INTEGER NOT NULL
            );
            """;
        command.ExecuteNonQuery();
    }

    private void MigratePreferencesCart()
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
                items.Clear();
                foreach (var item in savedItems)
                {
                    items.Add(item);
                }

                Persist();
            }
        }
        catch (JsonException)
        {
            items.Clear();
        }
        finally
        {
            Preferences.Remove(CartStorageKey);
        }
    }
}
