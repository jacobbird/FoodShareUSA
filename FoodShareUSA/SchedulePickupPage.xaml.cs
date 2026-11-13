using FoodShareUSA.ViewModels;
using FoodShareUSA.Services;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class SchedulePickupPage : ContentPage
{
    public SchedulePickupPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
        BindingContext = new SchedulePickupViewModel(
            services.GetRequiredService<IPickupScheduleService>());
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await ((SchedulePickupViewModel)BindingContext).LoadRestaurantsAsync();
    }
}
