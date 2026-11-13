using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using System.Collections.ObjectModel;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class SchedulePickupViewModel : INotifyPropertyChanged
{
    private const string FrequencyKey = "FoodShareUSA.PickupFrequency";
    private const string WeekdayKey = "FoodShareUSA.PickupWeekday";
    private const string StartDateKey = "FoodShareUSA.PickupStartDate";
    private const string DeliveryTimeKey = "FoodShareUSA.PickupDeliveryTime";
    private readonly IPickupScheduleService pickupScheduleService;
    private string selectedFrequency;
    private string selectedWeekday;
    private string restaurantName;
    private string restaurantAddress;
    private Restaurant? selectedRestaurant;
    private DateTime startDate;
    private TimeSpan deliveryTime;
    private string? message;

    public SchedulePickupViewModel(
        IPickupScheduleService pickupScheduleService)
    {
        this.pickupScheduleService = pickupScheduleService;
        Frequencies = ["Daily", "Weekly"];
        Weekdays = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
        BrowseRestaurantsCommand = new Command(async () => await BrowseRestaurantsAsync());
        selectedFrequency = Preferences.Get(FrequencyKey, "Daily");
        selectedWeekday = Preferences.Get(WeekdayKey, DateTime.Today.DayOfWeek.ToString());
        restaurantName = string.Empty;
        restaurantAddress = string.Empty;
        startDate = DateTime.TryParse(Preferences.Get(StartDateKey, string.Empty), out var savedDate)
            ? savedDate
            : DateTime.Today;
        deliveryTime = TimeSpan.TryParse(Preferences.Get(DeliveryTimeKey, "12:00"), out var savedTime)
            ? savedTime
            : TimeSpan.FromHours(12);
        ContinueCommand = new Command(async () => await ContinueAsync());
    }

    public IReadOnlyList<string> Frequencies { get; }

    public IReadOnlyList<string> Weekdays { get; }

    public ObservableCollection<Restaurant> Restaurants { get; } = [];

    public Restaurant? SelectedRestaurant
    {
        get => selectedRestaurant;
        set
        {
            if (SetProperty(ref selectedRestaurant, value))
            {
                RestaurantName = value?.Name ?? string.Empty;
                RestaurantAddress = value?.Address ?? string.Empty;
            }
        }
    }

    public ICommand BrowseRestaurantsCommand { get; }

    public DateTime MinimumDate => DateTime.Today;

    public string RestaurantName
    {
        get => restaurantName;
        set => SetProperty(ref restaurantName, value ?? string.Empty);
    }

    public string RestaurantAddress
    {
        get => restaurantAddress;
        set => SetProperty(ref restaurantAddress, value ?? string.Empty);
    }

    public string SelectedFrequency
    {
        get => selectedFrequency;
        set
        {
            if (SetProperty(ref selectedFrequency, value ?? "Daily"))
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsWeekly)));
            }
        }
    }

    public TimeSpan DeliveryTime
    {
        get => deliveryTime;
        set => SetProperty(ref deliveryTime, value);
    }

    public string SelectedWeekday
    {
        get => selectedWeekday;
        set => SetProperty(ref selectedWeekday, value ?? DateTime.Today.DayOfWeek.ToString());
    }

    public DateTime StartDate
    {
        get => startDate;
        set => SetProperty(ref startDate, value.Date);
    }

    public bool IsWeekly => SelectedFrequency == "Weekly";

    public string? Message
    {
        get => message;
        private set => SetProperty(ref message, value);
    }

    public ICommand ContinueCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task LoadRestaurantsAsync(CancellationToken cancellationToken = default)
    {
        var restaurants = await pickupScheduleService.GetRestaurantsAsync(cancellationToken);
        Restaurants.Clear();
        foreach (var restaurant in restaurants)
        {
            Restaurants.Add(restaurant);
        }

        SelectedRestaurant = null;
    }

    private async Task ContinueAsync()
    {
        if (SelectedRestaurant is null)
        {
            Message = "Choose a restaurant from the sample list first.";
            return;
        }

        if (IsWeekly && string.IsNullOrWhiteSpace(SelectedWeekday))
        {
            Message = "Choose a day for your weekly pickup.";
            return;
        }

        if (string.IsNullOrWhiteSpace(RestaurantName) || string.IsNullOrWhiteSpace(RestaurantAddress))
        {
            Message = "Enter the restaurant name and address.";
            return;
        }

        var restaurant = SelectedRestaurant with
        {
            Name = RestaurantName.Trim(),
            Address = RestaurantAddress.Trim()
        };
        var schedule = new PickupSchedule(
            Guid.NewGuid(),
            SelectedFrequency,
            SelectedWeekday,
            StartDate,
            DeliveryTime,
            restaurant);

        try
        {
            await pickupScheduleService.SaveAsync(schedule);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Message = "The pickup could not be saved to local storage. Please try again.";
            return;
        }

        Preferences.Set(FrequencyKey, SelectedFrequency);
        Preferences.Set(WeekdayKey, SelectedWeekday);
        Preferences.Set(StartDateKey, StartDate.ToString("O"));
        Preferences.Set(DeliveryTimeKey, DeliveryTime.ToString("c"));
        Message = $"{SelectedFrequency} pickup saved{(IsWeekly ? $" for {SelectedWeekday}s" : string.Empty)}.";
        await NavigateToRestaurantAsync();
    }

    private async Task BrowseRestaurantsAsync()
    {
        if (SelectedRestaurant is null)
        {
            Message = "Choose a restaurant from the sample list first.";
            return;
        }

        await NavigateToRestaurantAsync();
    }

    private Task NavigateToRestaurantAsync()
    {
        var route = $"//RestaurantList?restaurantId={SelectedRestaurant!.Id}";
        return Shell.Current.GoToAsync(route);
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
