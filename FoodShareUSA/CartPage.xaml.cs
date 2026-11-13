using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class CartPage : ContentPage
{
    public CartPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
        BindingContext = new CartViewModel(services.GetRequiredService<FoodShareUSA.Services.ICartService>());
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ((CartViewModel)BindingContext).Refresh();
    }
}
