using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public interface IPickupScheduleService
{
    Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken cancellationToken = default);

    Task<Restaurant?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<RestaurantMenuItem>> GetMenuAsync(Guid restaurantId, CancellationToken cancellationToken = default);

    Task SaveAsync(PickupSchedule schedule, CancellationToken cancellationToken = default);
}
