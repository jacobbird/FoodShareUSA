using FoodShareUSA.Api.Data;
using FoodShareUSA.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodShareUSA.Api.Services;

public sealed class RestaurantCatalogService(AppDbContext dbContext)
{
    public Task<List<RestaurantCatalog>> GetRestaurantsAsync(CancellationToken cancellationToken = default) =>
        dbContext.Restaurants.AsNoTracking().OrderBy(item => item.Name).ToListAsync(cancellationToken);

    public Task<RestaurantCatalog?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default) =>
        dbContext.Restaurants.AsNoTracking().SingleOrDefaultAsync(item => item.Id == id, cancellationToken);

    public Task<List<MenuCatalogItem>> GetMenuAsync(Guid restaurantId, CancellationToken cancellationToken = default) =>
        dbContext.MenuItems.AsNoTracking().Where(item => item.RestaurantId == restaurantId)
            .OrderBy(item => item.Name).ToListAsync(cancellationToken);
}
