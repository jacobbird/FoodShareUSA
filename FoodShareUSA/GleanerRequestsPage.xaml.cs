using FoodShareUSA.Services;
using FoodShareUSA.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace FoodShareUSA;

public partial class GleanerRequestsPage : ContentPage
{
    private readonly DriverDashboardViewModel viewModel;
    private bool isDriver = true;

    public GleanerRequestsPage()
    {
        InitializeComponent();
        var services = IPlatformApplication.Current?.Services
            ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");

        viewModel = new DriverDashboardViewModel(
            services.GetRequiredService<IOrderWorkflowClient>(),
            services.GetRequiredService<IDeviceLocationService>());
        BindingContext = viewModel;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        var roles = (Shell.Current as AppShell)?.CurrentRoles;
        isDriver = roles is null || roles.Contains("Driver", StringComparer.OrdinalIgnoreCase);
        var isDonor = roles is not null && roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase);
        DriverSection.IsVisible = isDriver;
        GleanerCrewSection.IsVisible = isDriver;
        DonorCrewSection.IsVisible = isDonor;

        if (isDriver)
        {
            await ShowCrewRosterAsync();
            await viewModel.StartAsync();
        }

        if (isDonor)
        {
            await ShowDonorCrewsAsync();
        }
    }

    private static View CrewCard(string title, string detail, string members) => new Border
    {
        Padding = 12,
        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 8 },
        BackgroundColor = Color.FromArgb("#F2FFFFFF"),
        Content = new VerticalStackLayout
        {
            Spacing = 4,
            Children =
            {
                new Label { Text = title, FontAttributes = FontAttributes.Bold },
                new Label { Text = detail },
                new Label { Text = members }
            }
        }
    };

    // Gleaners see every crew and who is on it.
    private async Task ShowCrewRosterAsync()
    {
        GleanerCrewList.Children.Clear();
        try
        {
            var crews = await IPlatformApplication.Current!.Services.GetRequiredService<ICrewService>().GetCrewsAsync();
            foreach (var crew in crews.OrderByDescending(c => c.CreatedAt))
            {
                GleanerCrewList.Children.Add(CrewCard(crew.Name, "Crew members", crew.MembersText));
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
        }

        if (GleanerCrewList.Children.Count == 0)
        {
            GleanerCrewList.Children.Add(new Label { Text = "No crews yet. Create one on the Crews page." });
        }
    }

    // Donors see the crew and place in line for each of their orders.
    private async Task ShowDonorCrewsAsync()
    {
        DonorCrewList.Children.Clear();
        try
        {
            var services = IPlatformApplication.Current?.Services
                ?? throw new InvalidOperationException("The MAUI service provider is unavailable.");
            var orders = await services.GetRequiredService<IOrderWorkflowClient>().GetRestaurantQueueAsync();
            var queue = services.GetRequiredService<IGleanerQueueService>();
            var crews = await services.GetRequiredService<ICrewService>().GetCrewsAsync();
            foreach (var order in orders.OrderByDescending(o => o.CreatedAt))
            {
                var status = await queue.GetStatusAsync(order.Id);
                if (status is null)
                {
                    continue;
                }

                var members = crews.FirstOrDefault(crew => crew.Name == status.Crew)?.MembersText ?? string.Empty;

                var position = status.IsWaiting
                    ? $"#{status.Position} in line of {status.CrewQueueLength}"
                    : "Left the waiting line";
                DonorCrewList.Children.Add(CrewCard($"{status.Crew} - order {order.Id.ToString("D")[..8]}", position, members));
            }

            if (DonorCrewList.Children.Count == 0)
            {
                DonorCrewList.Children.Add(new Label { Text = "No gleaner crews assigned yet." });
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            DonorCrewList.Children.Add(new Label { Text = "Could not load your gleaner crews.", TextColor = Color.FromArgb("#B3261E") });
        }
    }

    protected override void OnDisappearing()
    {
        if (isDriver)
        {
            viewModel.Stop();
        }
        base.OnDisappearing();
    }
}
