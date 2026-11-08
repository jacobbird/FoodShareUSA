using Microsoft.Extensions.DependencyInjection;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;

namespace FoodShareUSA;

public partial class RestaurantListPage : ContentPage
{
    public RestaurantListPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        BindingContext = new RestaurantListViewModel(services.GetRequiredService<IRestaurantService>());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((RestaurantListViewModel)BindingContext).LoadAsync();
    }

    private async void OnRestaurantSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is Restaurant restaurant)
        {
            if (sender is CollectionView collectionView)
            {
                collectionView.SelectedItem = null;
            }

            await ((RestaurantListViewModel)BindingContext).SelectRestaurantCommand.ExecuteAsync(restaurant);
        }
    }
}
