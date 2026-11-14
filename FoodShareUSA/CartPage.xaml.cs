using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class CartPage : ContentPage
{
    public CartViewModel ViewModel { get; }

    public CartPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
        ViewModel = new CartViewModel(services.GetRequiredService<FoodShareUSA.Services.ICartService>());
        BindingContext = ViewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        ViewModel.Refresh();
    }
}
