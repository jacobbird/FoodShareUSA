using FoodShareUSA.Models;
using CatalogMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public static class DemoCatalog
{
    public static readonly IReadOnlyList<Restaurant> Restaurants =
    [
        new(Guid.Parse("10000000-0000-0000-0000-000000000001"), "Community Kitchen", "Fresh, nourishing meals made with local ingredients.", "120 Market Street, Seattle, WA", "Open today, 10 AM–8 PM"),
        new(Guid.Parse("10000000-0000-0000-0000-000000000002"), "Green Table Co-op", "Seasonal plant-forward plates and produce boxes.", "45 Pine Avenue, Seattle, WA", "Open today, 11 AM–7 PM"),
        new(Guid.Parse("10000000-0000-0000-0000-000000000003"), "Harbor Bakery", "Bread, pastries, and neighborhood favorites.", "8 Harbor Way, Seattle, WA", "Open today, 7 AM–4 PM")
    ];

    private static readonly IReadOnlyDictionary<Guid, IReadOnlyList<CatalogMenuItem>> Menus = new Dictionary<Guid, IReadOnlyList<CatalogMenuItem>>
    {
        [Restaurants[0].Id] =
        [
            new(Guid.Parse("20000000-0000-0000-0000-000000000001"), "Family Meal Box", "A balanced meal with grains, vegetables, and a daily special.", 12.50m, true, "Prepared/Deli"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000002"), "Bakery", "A shareable selection of fresh seasonal fruit.", 8.00m, true, "Produce"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000003"), "Vegetable Soup", "House-made soup with local vegetables.", 6.50m, true, "Prepared/Deli"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000008"), "Garden Salad", "Crisp greens with seasonal vegetables and vinaigrette.", 9.00m, true, "Prepared/Deli")
        ],
        [Restaurants[1].Id] =
        [
            new(Guid.Parse("20000000-0000-0000-0000-000000000004"), "Harvest Bowl", "Brown rice, roasted vegetables, and herb dressing.", 11.00m, true, "Prepared/Deli"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000005"), "Market Produce Box", "A weekly assortment from nearby farms.", 18.00m, true, "Produce"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000009"), "Lentil Stew", "Slow-simmered lentils with tomatoes and herbs.", 10.50m, true, "Prepared/Deli"),
            new(Guid.Parse("20000000-0000-0000-0000-00000000000b"), "Banana Box", "A box of fresh bananas.", 12.00m, true, "Bakery")
        ],
        [Restaurants[2].Id] =
        [
            new(Guid.Parse("20000000-0000-0000-0000-000000000006"), "Sourdough Loaf", "Naturally leavened neighborhood sourdough.", 7.50m, true, "Bakery"),
            new(Guid.Parse("20000000-0000-0000-0000-000000000007"), "Pastry Assortment", "Six assorted pastries baked this morning.", 14.00m, true, "Bakery"),
            new(Guid.Parse("20000000-0000-0000-0000-00000000000a"), "Seeded Bagel", "Fresh baked bagel with toasted seeds.", 3.50m, true, "Bakery")
        ]
    };

    public static Restaurant? GetRestaurant(Guid id) => Restaurants.FirstOrDefault(item => item.Id == id);

    public static IReadOnlyList<CatalogMenuItem> GetMenu(Guid restaurantId) => Menus.GetValueOrDefault(restaurantId, []);
}
