using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class CrewsPage : ContentPage
{
    private readonly CrewsViewModel viewModel;

    public CrewsPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        viewModel = new CrewsViewModel(services.GetRequiredService<ICrewService>());
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await viewModel.LoadAsync();
    }
}
