using FoodShareUSA.ViewModels;
using FoodShareUSA.Services;
using FoodShareUSA.Models;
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

        var roles = (Shell.Current as AppShell)?.CurrentRoles;
        var isDonor = roles is not null && roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase);
        DonorStatusSection.IsVisible = isDonor;
        if (isDonor)
        {
            await ShowDonorStatusAsync();
        }
    }

    private async Task ShowDonorStatusAsync()
    {
        DonorStatusList.Children.Clear();
        try
        {
            var services = IPlatformApplication.Current?.Services
                ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
            var client = services.GetRequiredService<IOrderWorkflowClient>();
            var queue = services.GetRequiredService<IGleanerQueueService>();
            var crews = await services.GetRequiredService<ICrewService>().GetCrewsAsync();
            foreach (var order in (await client.GetRestaurantQueueAsync()).OrderByDescending(o => o.CreatedAt).Take(5))
            {
                var row = new DonorOrderRow(order, 0);
                var crew = await queue.GetStatusAsync(order.Id);
                var members = crew is null ? string.Empty : crews.FirstOrDefault(c => c.Name == crew.Crew)?.MembersText ?? string.Empty;


                var card = new VerticalStackLayout { Spacing = 4 };
                card.Children.Add(new Label { Text = $"Order {row.OrderGuid[..8]} - {row.StatusLabel}", FontAttributes = FontAttributes.Bold });
                card.Children.Add(new Label { Text = row.ProgressText });
                if (crew is not null)
                {
                    card.Children.Add(new Label { Text = crew.Crew, FontAttributes = FontAttributes.Italic });
                    card.Children.Add(new Label { Text = members });
                }

                if (row.CanCheckIn)
                {
                    var button = new Button { Text = "Check in gleaner crew" };
                    button.Clicked += async (_, _) =>
                    {
                        try
                        {
                            await client.UpdateRestaurantOrderStatusAsync(order.Id, "InTransit");
                        }
                        catch (HttpRequestException)
                        {
                            await DisplayAlert("Could not update", "Refresh and try again.", "OK");
                        }

                        await ShowDonorStatusAsync();
                    };
                    card.Children.Add(button);
                }

                DonorStatusList.Children.Add(new Border { Padding = 12, StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 }, Content = card });
            }

            if (DonorStatusList.Children.Count == 0)
            {
                DonorStatusList.Children.Add(new Label { Text = "No pickup requests yet." });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            DonorStatusList.Children.Add(new Label { Text = "Could not load your pickup status.", TextColor = Color.FromArgb("#B3261E") });
        }
    }
}
