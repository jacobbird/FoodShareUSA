using Microsoft.Extensions.DependencyInjection;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;

namespace FoodShareUSA;

public partial class RestaurantListPage : ContentPage, IQueryAttributable
{
    private Guid? selectedRestaurantId;

    public RestaurantListPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        BindingContext = new RestaurantListViewModel(services.GetRequiredService<IPickupScheduleService>());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((RestaurantListViewModel)BindingContext).LoadAsync(selectedRestaurantId);
    }

    public void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        selectedRestaurantId = query.TryGetValue("restaurantId", out var value)
            && Guid.TryParse(value?.ToString(), out var restaurantId)
                ? restaurantId
                : null;
    }

    private async void OnViewRestaurantClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Restaurant restaurant })
        {
            await ((RestaurantListViewModel)BindingContext).SelectRestaurantCommand.ExecuteAsync(restaurant);
        }
    }

    private async void OnShowOnMapClicked(object? sender, EventArgs e)
    {
        if (sender is Button { CommandParameter: Restaurant restaurant })
        {
            await ((RestaurantListViewModel)BindingContext).OpenMapCommand.ExecuteAsync(restaurant);
        }
    }
}
