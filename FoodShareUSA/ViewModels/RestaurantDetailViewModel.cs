using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;
using Microsoft.Maui.ApplicationModel;
using RestaurantMenuItem = FoodShareUSA.Models.MenuItem;

namespace FoodShareUSA.ViewModels;

public sealed class RestaurantDetailViewModel : INotifyPropertyChanged
{
    public static string[] MenuCategories { get; } =
    [
        "Bakery",
        "Beverage",
        "Dairy",
        "Meat",
        "Mix (dry-frozen)",
        "Prepared/Deli",
        "Produce"
    ];

    private readonly IPickupScheduleService pickupScheduleService;
    private readonly ICartService cartService;
    private Restaurant? restaurant;
    private readonly List<RestaurantMenuItem> allMenuItems = [];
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
        DecreaseBananaBoxCommand = new Command<RestaurantMenuItem?>(DecreaseBananaBox);
        DecreaseMenuItemCommand = new Command<RestaurantMenuItem?>(DecreaseMenuItem);
        cartService.Changed += OnCartChanged;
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

    public string RestaurantName => Restaurant?.Name ?? "Donor details";

    public string Details => Restaurant?.Description ?? string.Empty;

    public string Availability => Restaurant?.Availability ?? string.Empty;

    public string Address => Restaurant?.Address ?? string.Empty;

    public ObservableCollection<RestaurantMenuItem> Menu { get; } = [];

    public ObservableCollection<MenuCategorySection> MenuSections { get; } = [];

    public IAsyncRelayCommand<RestaurantMenuItem?> AddToCartCommand { get; }

    public IAsyncRelayCommand ViewCartCommand { get; }

    public ICommand DecreaseBananaBoxCommand { get; }

    public ICommand DecreaseMenuItemCommand { get; }

    public IAsyncRelayCommand OpenMapCommand { get; }

    public IAsyncRelayCommand GoBackCommand { get; }

    public string? CartMessage
    {
        get => cartMessage;
        private set => SetProperty(ref cartMessage, value);
    }

    private static Task ViewCartAsync()
    {
        return Shell.Current.GoToAsync("//Cart");
    }

    public int CartItemCount => cartService.ItemCount;

    public int BananaBoxCount => cartService.Items
        .Where(item => item.RestaurantId == Restaurant?.Id && item.Name == "Banana Box")
        .Sum(item => item.Quantity);

    public int GetMenuItemQuantity(RestaurantMenuItem? menuItem)
    {
        if (menuItem is null || Restaurant is null)
        {
            return 0;
        }

        return cartService.Items.FirstOrDefault(item =>
            item.RestaurantId == Restaurant.Id && item.MenuItemId == menuItem.Id)?.Quantity ?? 0;
    }

    private void DecreaseBananaBox(RestaurantMenuItem? item)
    {
        if (item is null || Restaurant is null)
        {
            return;
        }

        var cartItem = cartService.Items.FirstOrDefault(cartItem =>
            cartItem.RestaurantId == Restaurant.Id && cartItem.MenuItemId == item.Id);
        if (cartItem is not null)
        {
            cartService.DecreaseQuantity(cartItem);
            CartMessage = $"Banana Boxes in cart: {BananaBoxCount}.";
        }
    }

    private void DecreaseMenuItem(RestaurantMenuItem? menuItem)
    {
        if (menuItem is null || Restaurant is null)
        {
            return;
        }

        var cartItem = cartService.Items.FirstOrDefault(item =>
            item.RestaurantId == Restaurant.Id && item.MenuItemId == menuItem.Id);
        if (cartItem is not null)
        {
            cartService.DecreaseQuantity(cartItem);
        }
    }

    private void OnCartChanged(object? sender, EventArgs e)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BananaBoxCount)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartItemCount)));
        UpdateMenuItemQuantities();
    }

    private void UpdateMenuItemQuantities()
    {
        foreach (var menuItem in allMenuItems)
        {
            menuItem.CartQuantity = GetMenuItemQuantity(menuItem);
        }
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
            var replaceCart = await Shell.Current.DisplayAlertAsync(
                "Change donor?",
                $"Your cart contains items from {cartService.Items[0].RestaurantName}. Replace them with items from {Restaurant.Name}?",
                "Replace cart",
                "Keep current cart");

            if (!replaceCart)
            {
                return;
            }

            cartService.Clear();
        }

        if (menuItem.IsBananaBox)
        {
            if (!cartService.TryAddBananaBox(menuItem, Restaurant, 100))
            {
                CartMessage = "Maximum 100 Banana Boxes allowed in the cart.";
                return;
            }

            CartMessage = $"Banana Boxes in cart: {BananaBoxCount}.";
            return;
        }

        cartService.Add(menuItem, Restaurant);
        cartItemCount = cartService.ItemCount;
        CartMessage = $"{menuItem.Name} added to cart ({cartItemCount} item{(cartItemCount == 1 ? string.Empty : "s")}).";
        await Task.CompletedTask;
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
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BananaBoxCount)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CartItemCount)));
            Menu.Clear();
            MenuSections.Clear();
            allMenuItems.Clear();

            if (Restaurant is null)
            {
                ErrorMessage = "Donor could not be found.";
                return;
            }

            var menu = await pickupScheduleService.GetMenuAsync(restaurantId, cancellationToken);
            allMenuItems.AddRange(menu);
            UpdateMenuItemQuantities();
            foreach (var menuItem in allMenuItems)
            {
                Menu.Add(menuItem);
            }

            foreach (var category in MenuCategories)
            {
                var section = new MenuCategorySection(category);
                foreach (var menuItem in allMenuItems.Where(item =>
                             string.Equals(NormalizeCategory(item.Category), category, StringComparison.OrdinalIgnoreCase)))
                {
                    section.Items.Add(menuItem);
                }

                MenuSections.Add(section);
            }

            foreach (var group in allMenuItems
                         .GroupBy(item => NormalizeCategory(item.Category), StringComparer.OrdinalIgnoreCase)
                         .Where(group => !MenuCategories.Contains(group.Key, StringComparer.OrdinalIgnoreCase)))
            {
                var section = new MenuCategorySection(group.Key);
                foreach (var menuItem in group)
                {
                    section.Items.Add(menuItem);
                }

                MenuSections.Add(section);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            ErrorMessage = "Donor details could not be loaded. Please try again.";
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static string NormalizeCategory(string category)
    {
        var trimmedCategory = category.Trim();
        if (trimmedCategory.Length == 0)
        {
            return "Non-Food";
        }

        return string.Equals(trimmedCategory, "Mix (dry+frozed)", StringComparison.OrdinalIgnoreCase)
            || string.Equals(trimmedCategory, "Mix (dry + frozen)", StringComparison.OrdinalIgnoreCase)
            ? "Mix (dry-frozen)"
            : trimmedCategory;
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
