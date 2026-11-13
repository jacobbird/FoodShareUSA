using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FoodShareUSA.Models;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.Services;

public sealed class HttpRestaurantService(HttpClient httpClient) : IRestaurantService
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public Task<IReadOnlyList<Restaurant>> GetRestaurants(CancellationToken cancellationToken = default)
    {
        return GetRestaurantsAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<Restaurant>> GetRestaurantsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var restaurants = await httpClient.GetFromJsonAsync<List<Restaurant>>(
                "restaurants",
                JsonOptions,
                cancellationToken);

            return restaurants is { Count: > 0 } ? restaurants : DemoCatalog.Restaurants;
        }
        catch (HttpRequestException)
        {
            return DemoCatalog.Restaurants;
        }
    }

    public Task<Restaurant?> GetRestaurant(Guid id, CancellationToken cancellationToken = default)
    {
        return GetRestaurantAsync(id, cancellationToken);
    }

    public async Task<Restaurant?> GetRestaurantAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.GetAsync($"restaurants/{id}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return DemoCatalog.GetRestaurant(id);
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Restaurant>(JsonOptions, cancellationToken);
    }

    public Task<IReadOnlyList<RestaurantMenuItem>> GetMenu(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        return GetMenuAsync(restaurantId, cancellationToken);
    }

    public async Task<IReadOnlyList<RestaurantMenuItem>> GetMenuAsync(
        Guid restaurantId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var menu = await httpClient.GetFromJsonAsync<List<RestaurantMenuItem>>(
                $"restaurants/{restaurantId}/menu",
                JsonOptions,
                cancellationToken);

            return menu is { Count: > 0 } ? menu : DemoCatalog.GetMenu(restaurantId);
        }
        catch (HttpRequestException)
        {
            return DemoCatalog.GetMenu(restaurantId);
        }
    }

    public async Task<Order?> GetOrderAsync(Guid id, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.GetAsync($"api/orders/{id}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Order>(JsonOptions, cancellationToken);
    }

    public async Task<Order> CreateOrderAsync(Order order, CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PostAsJsonAsync(
            "api/orders",
            order,
            JsonOptions,
            cancellationToken);

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Order>(JsonOptions, cancellationToken)
            ?? throw new InvalidOperationException("The order API returned an empty response.");
    }

    public async Task<IReadOnlyList<Order>> GetOrdersForUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        var orders = await httpClient.GetFromJsonAsync<List<Order>>(
            $"api/users/{userId}/orders",
            JsonOptions,
            cancellationToken);

        return orders ?? [];
    }

    public async Task<Order?> UpdateOrderStatusAsync(
        Guid id,
        string status,
        CancellationToken cancellationToken = default)
    {
        using HttpResponseMessage response = await httpClient.PutAsJsonAsync(
            $"api/orders/{id}/status",
            new { status },
            JsonOptions,
            cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<Order>(JsonOptions, cancellationToken);
    }
}
