using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class DonorStatusPage : ContentPage
{
    private readonly DonorStatusViewModel viewModel;

    public DonorStatusPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        viewModel = new DonorStatusViewModel(services.GetRequiredService<IOrderWorkflowClient>(), services.GetRequiredService<IPickupScheduleService>());
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.StartAsync();
    }

    protected override void OnDisappearing()
    {
        viewModel.Stop();
        base.OnDisappearing();
    }
}
