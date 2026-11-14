using FoodShareUSA.Models;
using CatalogMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public static class DemoCatalog
{
    public static readonly Restaurant[] Restaurants =
    [
        new(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Community Kitchen", "Fresh, nourishing meals made with local ingredients.", "120 Market Street, Seattle, WA", "Open today, 10 AM–8 PM"),
        new(Guid.Parse("10000000-0000-0000-0000-000000000002"), "Green Table Co-op", "Seasonal plant-forward plates and produce boxes.", "45 Pine Avenue, Seattle, WA", "Open today, 11 AM–7 PM"),
        new(Guid.Parse("10000000-0000-0000-0000-000000000003"), "Harbor Bakery", "Bread, pastries, and neighborhood favorites.", "8 Harbor Way, Seattle, WA", "Open today, 7 AM–4 PM")
    ];

    private static readonly (string Name, string Description, string Category, decimal UnitPrice)[] MenuTemplates =
    [
        ("Bakery", "An assortment of bread items of all different types.", "Bakery", 8.00m),
        ("Beverage", "Drinks and more than just sodas.", "Beverage", 3.00m),
        ("Dairy", "Milk, yogurt and more.", "Dairy", 6.00m),
        ("Meat", "Poultry, pork, beef, fish and more.", "Meat", 12.00m),
        ("Mix (dry-frozen)", "Mostly frozen food.", "Mix (dry-frozen)", 10.00m),
        ("Prepared/Deli", "Sandwiches.", "Prepared/Deli", 9.00m),
        ("Produce", "Fruits and vegetables.", "Produce", 7.00m)
    ];

    private static readonly IReadOnlyDictionary<Guid, IReadOnlyList<CatalogMenuItem>> Menus = new Dictionary<Guid, IReadOnlyList<CatalogMenuItem>>
    {
        [Restaurants[0].Id] = CreateMenu(0x100),
        [Restaurants[1].Id] = CreateMenu(0x110),
        [Restaurants[2].Id] = CreateMenu(0x120)
    };

    private static IReadOnlyList<CatalogMenuItem> CreateMenu(int firstId)
    {
        return MenuTemplates
            .Select((template, index) => new CatalogMenuItem(
                Guid.Parse($"20000000-0000-0000-0000-{firstId + index:x12}"),
                template.Name,
                template.Description,
                40m,
                template.UnitPrice,
                true,
                template.Category))
            .ToArray();
    }

    public static Restaurant? GetRestaurant(Guid id) => Restaurants.FirstOrDefault(item => item.Id == id);

    public static IReadOnlyList<CatalogMenuItem> GetMenu(Guid restaurantId) => Menus.GetValueOrDefault(restaurantId, []);
}
