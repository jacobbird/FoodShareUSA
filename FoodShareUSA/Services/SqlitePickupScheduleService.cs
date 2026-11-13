using FoodShareUSA.Models;
using Microsoft.Data.Sqlite;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public sealed class SqlitePickupScheduleService : IPickupScheduleService
{
    private readonly string connectionString;

    public SqlitePickupScheduleService()
    {
        connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(FileSystem.AppDataDirectory, "foodshareusa-cart.db")
        }.ToString();
        InitializeDatabase();
    }

    public Task SaveAsync(PickupSchedule schedule, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();

        using (var restaurant = connection.CreateCommand())
        {
            restaurant.Transaction = transaction;
            restaurant.CommandText = """
                INSERT INTO Restaurants (Id, Name, Description, Address, Availability)
                VALUES ($id, $name, $description, $address, $availability)
                ON CONFLICT(Id) DO UPDATE SET
                    Name = excluded.Name,
                    Description = excluded.Description,
                    Address = excluded.Address,
                    Availability = excluded.Availability;
                """;
            restaurant.Parameters.AddWithValue("$id", schedule.Restaurant.Id.ToString());
            restaurant.Parameters.AddWithValue("$name", schedule.Restaurant.Name);
            restaurant.Parameters.AddWithValue("$description", schedule.Restaurant.Description);
            restaurant.Parameters.AddWithValue("$address", schedule.Restaurant.Address);
            restaurant.Parameters.AddWithValue("$availability", schedule.Restaurant.Availability);
            restaurant.ExecuteNonQuery();
        }

        using (var pickup = connection.CreateCommand())
        {
            pickup.Transaction = transaction;
            pickup.CommandText = """
                INSERT INTO PickupSchedules
                    (Id, RestaurantId, Frequency, Weekday, StartDate, DeliveryTime, RestaurantName, RestaurantAddress)
                VALUES
                    ($id, $restaurantId, $frequency, $weekday, $startDate, $deliveryTime, $restaurantName, $restaurantAddress);
                """;
            pickup.Parameters.AddWithValue("$id", schedule.Id.ToString());
            pickup.Parameters.AddWithValue("$restaurantId", schedule.Restaurant.Id.ToString());
            pickup.Parameters.AddWithValue("$frequency", schedule.Frequency);
            pickup.Parameters.AddWithValue("$weekday", schedule.Weekday);
            pickup.Parameters.AddWithValue("$startDate", schedule.StartDate.ToString("O"));
            pickup.Parameters.AddWithValue("$deliveryTime", schedule.DeliveryTime.ToString("c"));
            pickup.Parameters.AddWithValue("$restaurantName", schedule.Restaurant.Name);
            pickup.Parameters.AddWithValue("$restaurantAddress", schedule.Restaurant.Address);
            pickup.ExecuteNonQuery();
        }

        transaction.Commit();
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Description, Address, Availability FROM Restaurants ORDER BY Name;";
        using var reader = command.ExecuteReader();
        var restaurants = new List<Restaurant>();
        while (reader.Read())
        {
            restaurants.Add(new Restaurant(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4)));
        }

        return Task.FromResult<IReadOnlyList<Restaurant>>(restaurants);
    }

    public Task<Restaurant?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Description, Address, Availability FROM Restaurants WHERE Id = $id;";
        command.Parameters.AddWithValue("$id", id.ToString());
        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return Task.FromResult<Restaurant?>(null);
        }

        return Task.FromResult<Restaurant?>(new Restaurant(
            Guid.Parse(reader.GetString(0)),
            reader.GetString(1),
            reader.GetString(2),
            reader.GetString(3),
            reader.GetString(4)));
    }

    public Task<IReadOnlyList<RestaurantMenuItem>> GetMenuAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Id, Name, Description, Price, IsAvailable FROM MenuItems WHERE RestaurantId = $restaurantId ORDER BY Name;";
        command.Parameters.AddWithValue("$restaurantId", restaurantId.ToString());
        using var reader = command.ExecuteReader();
        var menu = new List<RestaurantMenuItem>();
        while (reader.Read())
        {
            menu.Add(new RestaurantMenuItem(
                Guid.Parse(reader.GetString(0)),
                reader.GetString(1),
                reader.GetString(2),
                decimal.Parse(reader.GetString(3), System.Globalization.CultureInfo.InvariantCulture),
                reader.GetInt32(4) != 0));
        }

        return Task.FromResult<IReadOnlyList<RestaurantMenuItem>>(menu);
    }

    private void InitializeDatabase()
    {
        using var connection = new SqliteConnection(connectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            CREATE TABLE IF NOT EXISTS Restaurants (
                Id TEXT NOT NULL PRIMARY KEY,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL,
                Address TEXT NOT NULL,
                Availability TEXT NOT NULL
            );
            CREATE TABLE IF NOT EXISTS PickupSchedules (
                Id TEXT NOT NULL PRIMARY KEY,
                RestaurantId TEXT NOT NULL,
                Frequency TEXT NOT NULL,
                Weekday TEXT NOT NULL,
                StartDate TEXT NOT NULL,
                DeliveryTime TEXT NOT NULL,
                RestaurantName TEXT NOT NULL,
                RestaurantAddress TEXT NOT NULL,
                FOREIGN KEY (RestaurantId) REFERENCES Restaurants(Id)
            );
            CREATE TABLE IF NOT EXISTS MenuItems (
                Id TEXT NOT NULL PRIMARY KEY,
                RestaurantId TEXT NOT NULL,
                Name TEXT NOT NULL,
                Description TEXT NOT NULL,
                Price TEXT NOT NULL,
                IsAvailable INTEGER NOT NULL,
                FOREIGN KEY (RestaurantId) REFERENCES Restaurants(Id)
            );
            """;
        command.ExecuteNonQuery();

        using var seed = connection.CreateCommand();
        seed.CommandText = """
            INSERT OR IGNORE INTO Restaurants (Id, Name, Description, Address, Availability)
            VALUES ($id, $name, $description, $address, $availability);
            """;
        var id = seed.Parameters.Add("$id", SqliteType.Text);
        var name = seed.Parameters.Add("$name", SqliteType.Text);
        var description = seed.Parameters.Add("$description", SqliteType.Text);
        var address = seed.Parameters.Add("$address", SqliteType.Text);
        var availability = seed.Parameters.Add("$availability", SqliteType.Text);
        foreach (var restaurant in DemoCatalog.Restaurants)
        {
            id.Value = restaurant.Id.ToString();
            name.Value = restaurant.Name;
            description.Value = restaurant.Description;
            address.Value = restaurant.Address;
            availability.Value = restaurant.Availability;
            seed.ExecuteNonQuery();
        }

        using var menuSeed = connection.CreateCommand();
        menuSeed.CommandText = """
            INSERT OR IGNORE INTO MenuItems (Id, RestaurantId, Name, Description, Price, IsAvailable)
            VALUES ($id, $restaurantId, $name, $description, $price, $isAvailable);
            """;
        var menuId = menuSeed.Parameters.Add("$id", SqliteType.Text);
        var restaurantId = menuSeed.Parameters.Add("$restaurantId", SqliteType.Text);
        var menuName = menuSeed.Parameters.Add("$name", SqliteType.Text);
        var menuDescription = menuSeed.Parameters.Add("$description", SqliteType.Text);
        var price = menuSeed.Parameters.Add("$price", SqliteType.Text);
        var isAvailable = menuSeed.Parameters.Add("$isAvailable", SqliteType.Integer);
        foreach (var restaurant in DemoCatalog.Restaurants)
        {
            foreach (var item in DemoCatalog.GetMenu(restaurant.Id))
            {
                menuId.Value = item.Id.ToString();
                restaurantId.Value = restaurant.Id.ToString();
                menuName.Value = item.Name;
                menuDescription.Value = item.Description;
                price.Value = item.Price.ToString(System.Globalization.CultureInfo.InvariantCulture);
                isAvailable.Value = item.IsAvailable ? 1 : 0;
                menuSeed.ExecuteNonQuery();
            }
        }
    }
}
