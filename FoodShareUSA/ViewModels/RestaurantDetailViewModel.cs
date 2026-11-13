using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using CommunityToolkit.Mvvm.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using Microsoft.Maui.ApplicationModel;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.ViewModels;

public sealed class RestaurantDetailViewModel : INotifyPropertyChanged
{
    private readonly IPickupScheduleService pickupScheduleService;
    private readonly ICartService cartService;
    private Restaurant? restaurant;
    private bool isBusy;
    private string? errorMessage;
    private string? cartMessage;
    private int cartItemCount;

    public RestaurantDetailViewModel(IPickupScheduleService pickupScheduleService, ICartService cartService)
    {
        this.pickupScheduleService = pickupScheduleService;
        this.cartService = cartService;
        AddToCartCommand = new AsyncRelayCommand<RestaurantMenuItem?>(AddToCartAsync);
        ViewCartCommand = new AsyncRelayCommand(ViewCartAsync);
        OpenMapCommand = new AsyncRelayCommand(OpenMapAsync);
        GoBackCommand = new AsyncRelayCommand(GoBackAsync);
    }

    public Restaurant? Restaurant
    {
        get => restaurant;
        private set
        {
            if (!SetProperty(ref restaurant, value))
            {
                return;
            }

            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(RestaurantName)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Details)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Availability)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Address)));
        }
    }

    public string RestaurantName => Restaurant?.Name ?? "Restaurant details";

    public string Details => Restaurant?.Description ?? string.Empty;

    public string Availability => Restaurant?.Availability ?? string.Empty;

    public string Address => Restaurant?.Address ?? string.Empty;

    public ObservableCollection<RestaurantMenuItem> Menu { get; } = [];

    public IAsyncRelayCommand<RestaurantMenuItem?> AddToCartCommand { get; }

    public IAsyncRelayCommand ViewCartCommand { get; }

    public IAsyncRelayCommand OpenMapCommand { get; }

    public IAsyncRelayCommand GoBackCommand { get; }

    public string? CartMessage
    {
        get => cartMessage;
        private set => SetProperty(ref cartMessage, value);
    }

    private async Task OpenMapAsync()
    {
        if (Restaurant is null)
        {
            return;
        }

        try
        {
            var destination = Uri.EscapeDataString($"{Restaurant.Name}, {Restaurant.Address}");
            await Launcher.Default.OpenAsync(new Uri($"https://www.google.com/maps/dir/?api=1&destination={destination}"));
        }
        catch (Exception ex) when (ex is FeatureNotSupportedException or InvalidOperationException or UriFormatException)
        {
            ErrorMessage = $"Unable to open directions for {Restaurant.Name}.";
        }
    }

    public bool IsBusy
    {
        get => isBusy;
        private set => SetProperty(ref isBusy, value);
    }

    public string? ErrorMessage
    {
        get => errorMessage;
        private set => SetProperty(ref errorMessage, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task AddToCartAsync(RestaurantMenuItem? menuItem)
    {
        if (menuItem is null || !menuItem.IsAvailable || Restaurant is null)
        {
            return;
        }

        var currentRestaurant = cartService.Items.FirstOrDefault()?.RestaurantId;
        if (currentRestaurant is Guid restaurantId && restaurantId != Restaurant.Id)
        {
            var replaceCart = await Shell.Current.DisplayAlert(
                "Change restaurant?",
                $"Your cart contains items from {cartService.Items[0].RestaurantName}. Replace them with items from {Restaurant.Name}?",
                "Replace cart",
                "Keep current cart");

            if (!replaceCart)
            {
                return;
            }

            cartService.Clear();
        }

        cartService.Add(menuItem, Restaurant);
        cartItemCount = cartService.ItemCount;
        CartMessage = $"{menuItem.Name} added to cart ({cartItemCount} item{(cartItemCount == 1 ? string.Empty : "s")}).";
        await Task.CompletedTask;
    }

    private static Task ViewCartAsync()
    {
        return Shell.Current.GoToAsync("//Cart");
    }

    private static async Task GoBackAsync()
    {
        if (Shell.Current.Navigation.NavigationStack.Count > 1)
        {
            await Shell.Current.GoToAsync("..");
        }
    }

    public async Task LoadAsync(Guid restaurantId, CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = null;

        try
        {
            Restaurant = await pickupScheduleService.GetRestaurantAsync(restaurantId, cancellationToken);
            Menu.Clear();

            if (Restaurant is null)
            {
                ErrorMessage = "Restaurant could not be found.";
                return;
            }

            var menu = await pickupScheduleService.GetMenuAsync(restaurantId, cancellationToken);
            foreach (var menuItem in menu)
            {
                Menu.Add(menuItem);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            ErrorMessage = "Restaurant details could not be loaded. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }
}
