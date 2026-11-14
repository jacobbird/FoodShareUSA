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
        command.CommandText = "SELECT Id, Name, Description, Weight, UnitPrice, IsAvailable, Category FROM MenuItems WHERE RestaurantId = $restaurantId ORDER BY Name;";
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
                decimal.Parse(reader.GetString(4), System.Globalization.CultureInfo.InvariantCulture),
                reader.GetInt32(5) != 0,
                reader.GetString(6)));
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
                Weight TEXT NOT NULL,
                UnitPrice TEXT NOT NULL,
                IsAvailable INTEGER NOT NULL,
                Category TEXT NOT NULL DEFAULT 'Non-Food',
                FOREIGN KEY (RestaurantId) REFERENCES Restaurants(Id)
            );
            CREATE TABLE IF NOT EXISTS AppMetadata (
                Key TEXT NOT NULL PRIMARY KEY,
                Value TEXT NOT NULL
            );
            """;
        command.ExecuteNonQuery();

        using (var migrate = connection.CreateCommand())
        {
            migrate.CommandText = "PRAGMA table_info(MenuItems);";
            using var reader = migrate.ExecuteReader();
            var hasCategory = false;
            while (reader.Read())
            {
                if (string.Equals(reader.GetString(1), "Category", StringComparison.OrdinalIgnoreCase))
                {
                    hasCategory = true;
                    break;
                }
            }

            if (!hasCategory)
            {
                using var alter = connection.CreateCommand();
                alter.CommandText = "ALTER TABLE MenuItems ADD COLUMN Category TEXT NOT NULL DEFAULT 'Non-Food';";
                alter.ExecuteNonQuery();
            }
        }

        var menuColumns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        using (var inspectMenuColumns = connection.CreateCommand())
        {
            inspectMenuColumns.CommandText = "PRAGMA table_info(MenuItems);";
            using var reader = inspectMenuColumns.ExecuteReader();
            while (reader.Read())
            {
                menuColumns.Add(reader.GetString(1));
            }
        }

        if (!menuColumns.Contains("UnitPrice") && menuColumns.Contains("Price"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE MenuItems RENAME COLUMN Price TO UnitPrice;";
            alter.ExecuteNonQuery();
            menuColumns.Add("UnitPrice");
        }

        if (!menuColumns.Contains("UnitPrice"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE MenuItems ADD COLUMN UnitPrice TEXT NOT NULL DEFAULT '0';";
            alter.ExecuteNonQuery();
        }

        if (!menuColumns.Contains("Weight"))
        {
            using var alter = connection.CreateCommand();
            alter.CommandText = "ALTER TABLE MenuItems ADD COLUMN Weight TEXT NOT NULL DEFAULT '0';";
            alter.ExecuteNonQuery();
        }

        const string menuCatalogVersion = "4";
        bool shouldResetMenuCatalog;
        using (var catalogVersionCommand = connection.CreateCommand())
        {
            catalogVersionCommand.CommandText = "SELECT Value FROM AppMetadata WHERE Key = 'DemoMenuCatalogVersion';";
            var storedMenuCatalogVersion = catalogVersionCommand.ExecuteScalar() as string;
            shouldResetMenuCatalog = !string.Equals(storedMenuCatalogVersion, menuCatalogVersion, StringComparison.Ordinal);
        }

        if (shouldResetMenuCatalog)
        {
            using var deleteMenuItems = connection.CreateCommand();
            deleteMenuItems.CommandText = "DELETE FROM MenuItems;";
            deleteMenuItems.ExecuteNonQuery();
        }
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
            INSERT OR IGNORE INTO MenuItems (Id, RestaurantId, Name, Description, Weight, UnitPrice, IsAvailable, Category)
            VALUES ($id, $restaurantId, $name, $description, $weight, $unitPrice, $isAvailable, $category);
            """;
        var menuId = menuSeed.Parameters.Add("$id", SqliteType.Text);
        var restaurantId = menuSeed.Parameters.Add("$restaurantId", SqliteType.Text);
        var menuName = menuSeed.Parameters.Add("$name", SqliteType.Text);
        var menuDescription = menuSeed.Parameters.Add("$description", SqliteType.Text);
        var weight = menuSeed.Parameters.Add("$weight", SqliteType.Text);
        var unitPrice = menuSeed.Parameters.Add("$unitPrice", SqliteType.Text);
        var isAvailable = menuSeed.Parameters.Add("$isAvailable", SqliteType.Integer);
        var category = menuSeed.Parameters.Add("$category", SqliteType.Text);
        foreach (var restaurant in DemoCatalog.Restaurants)
        {
            foreach (var item in DemoCatalog.GetMenu(restaurant.Id))
            {
                menuId.Value = item.Id.ToString();
                restaurantId.Value = restaurant.Id.ToString();
                menuName.Value = item.Name;
                menuDescription.Value = item.Description;
                weight.Value = item.Weight.ToString(System.Globalization.CultureInfo.InvariantCulture);
                unitPrice.Value = item.UnitPrice.ToString(System.Globalization.CultureInfo.InvariantCulture);
                isAvailable.Value = item.IsAvailable ? 1 : 0;
                category.Value = item.Category;
                menuSeed.ExecuteNonQuery();

                using var updateCategory = connection.CreateCommand();
                updateCategory.CommandText = "UPDATE MenuItems SET Name = $name, Description = $description, Weight = $weight, UnitPrice = $unitPrice, IsAvailable = $isAvailable, Category = $category WHERE Id = $id;";
                updateCategory.Parameters.AddWithValue("$name", item.Name);
                updateCategory.Parameters.AddWithValue("$description", item.Description);
                updateCategory.Parameters.AddWithValue("$weight", item.Weight.ToString(System.Globalization.CultureInfo.InvariantCulture));
                updateCategory.Parameters.AddWithValue("$unitPrice", item.UnitPrice.ToString(System.Globalization.CultureInfo.InvariantCulture));
                updateCategory.Parameters.AddWithValue("$isAvailable", item.IsAvailable ? 1 : 0);
                updateCategory.Parameters.AddWithValue("$category", item.Category);
                updateCategory.Parameters.AddWithValue("$id", item.Id.ToString());
                updateCategory.ExecuteNonQuery();
            }
        }

        if (shouldResetMenuCatalog)
        {
            using var updateMenuCatalogVersion = connection.CreateCommand();
            updateMenuCatalogVersion.CommandText = "INSERT INTO AppMetadata (Key, Value) VALUES ('DemoMenuCatalogVersion', $version) ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;";
            updateMenuCatalogVersion.Parameters.AddWithValue("$version", menuCatalogVersion);
            updateMenuCatalogVersion.ExecuteNonQuery();
        }
    }
}
