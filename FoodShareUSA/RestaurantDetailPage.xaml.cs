using Microsoft.Extensions.DependencyInjection;
using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;

namespace FoodShareUSA;

public partial class RestaurantDetailPage : ContentPage, IQueryAttributable
{
    public RestaurantDetailViewModel ViewModel { get; }

    public RestaurantDetailPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        ViewModel = new RestaurantDetailViewModel(
            services.GetRequiredService<IPickupScheduleService>(),
            services.GetRequiredService<ICartService>());
        BindingContext = ViewModel;
    }

    public async void ApplyQueryAttributes(IDictionary<string, object> query)
    {
        if (query.TryGetValue("restaurantId", out var value)
            && Guid.TryParse(value?.ToString(), out var restaurantId))
        {
            await ViewModel.LoadAsync(restaurantId);
        }
    }

    private async void OnAddToCartClicked(object? sender, EventArgs e)
    {
        if (sender is Button { BindingContext: FoodShareUSA.Models.MenuItem menuItem }
            && BindingContext is RestaurantDetailViewModel viewModel)
        {
            await viewModel.AddToCartCommand.ExecuteAsync(menuItem);
        }
    }
}