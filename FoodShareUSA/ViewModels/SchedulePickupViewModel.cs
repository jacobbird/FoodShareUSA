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
    private readonly IPickupScheduleApi? scheduleApi;
    private string selectedFrequency;
    private string restaurantName;
    private string restaurantAddress;
    private Restaurant? selectedRestaurant;
    private DateTime startDate;
    private TimeSpan deliveryTime;
    private string? message;

    public SchedulePickupViewModel(
        IPickupScheduleService pickupScheduleService,
        IPickupScheduleApi? scheduleApi = null)
    {
        this.pickupScheduleService = pickupScheduleService;
        this.scheduleApi = scheduleApi;
        DeleteScheduleCommand = new Command<ScheduleEntryDto>(async entry => await DeleteScheduleAsync(entry));
        Frequencies = ["Daily", "Weekly"];
        var savedDays = Preferences.Get(WeekdayKey, DateTime.Today.DayOfWeek.ToString())
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        DayOptions = [.. new[] { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" }
            .Select(day => new PickupDayOption(day, savedDays.Contains(day)))];
        SelectAllDaysCommand = new Command(() =>
        {
            var selectAll = DayOptions.Any(day => !day.IsSelected);
            foreach (var day in DayOptions)
            {
                day.IsSelected = selectAll;
            }
        });
        BrowseRestaurantsCommand = new Command(async () => await BrowseRestaurantsAsync());
        selectedFrequency = Preferences.Get(FrequencyKey, "Daily");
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

    public string[] Frequencies { get; }

    public PickupDayOption[] DayOptions { get; }

    public ICommand SelectAllDaysCommand { get; }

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
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDaily)));
            }
        }
    }

    public TimeSpan DeliveryTime
    {
        get => deliveryTime;
        set => SetProperty(ref deliveryTime, value);
    }

    // Selected days are kept in week order, for example "Monday,Wednesday".
    public string SelectedWeekday => string.Join(",", DayOptions.Where(day => day.IsSelected).Select(day => day.Name));

    public DateTime StartDate
    {
        get => startDate;
        set => SetProperty(ref startDate, value.Date);
    }

    public bool IsWeekly => SelectedFrequency == "Weekly";

    public bool IsDaily => !IsWeekly;

    public string? Message
    {
        get => message;
        private set => SetProperty(ref message, value);
    }

    public ICommand ContinueCommand { get; }

    public ObservableCollection<ScheduleEntryDto> Schedules { get; } = [];

    public ICommand DeleteScheduleCommand { get; }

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

    public async Task LoadSchedulesAsync()
    {
        if (scheduleApi is null)
        {
            return;
        }

        try
        {
            var schedules = await scheduleApi.GetMineAsync();
            Schedules.Clear();
            foreach (var schedule in schedules.OrderByDescending(entry => entry.CreatedAt))
            {
                Schedules.Add(schedule);
            }
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            // Not signed in or offline: the list stays empty.
        }
    }

    private async Task DeleteScheduleAsync(ScheduleEntryDto? entry)
    {
        if (entry is null || scheduleApi is null)
        {
            return;
        }

        try
        {
            await scheduleApi.DeleteAsync(entry.Id);
            Message = "Schedule deleted.";
        }
        catch (HttpRequestException)
        {
            Message = "The schedule could not be deleted.";
        }

        await LoadSchedulesAsync();
    }

    private async Task ContinueAsync()
    {
        if (IsWeekly && string.IsNullOrWhiteSpace(SelectedWeekday))
        {
            Message = "Choose at least one day for your weekly pickup.";
            return;
        }

        if (string.IsNullOrWhiteSpace(RestaurantName) || string.IsNullOrWhiteSpace(RestaurantAddress))
        {
            Message = "Choose a donor from the sample list or type the donor name and address.";
            return;
        }

        var restaurant = (SelectedRestaurant ?? new Restaurant(Guid.NewGuid(), string.Empty, string.Empty, string.Empty, string.Empty)) with
        {
            Name = RestaurantName.Trim(),
            Address = RestaurantAddress.Trim()
        };
        var schedule = new PickupSchedule(
            Guid.NewGuid(),
            SelectedFrequency,
            IsWeekly ? SelectedWeekday : "Every day",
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
        if (IsWeekly)
        {
            Preferences.Set(WeekdayKey, SelectedWeekday);
        }
        Preferences.Set(StartDateKey, StartDate.ToString("O"));
        Preferences.Set(DeliveryTimeKey, DeliveryTime.ToString("c"));
        var savedText = IsWeekly
            ? $"Weekly pickup saved for {string.Join(", ", DayOptions.Where(day => day.IsSelected).Select(day => day.Name + "s"))}."
            : "Daily pickup saved for every day of the week.";
        if (scheduleApi is not null)
        {
            try
            {
                await scheduleApi.CreateAsync(
                    schedule,
                    IsWeekly ? DayOptions.Where(day => day.IsSelected).Select(day => day.Name).ToArray() : []);
                await LoadSchedulesAsync();
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
            {
                savedText += " Sign in to share it with gleaners.";
            }
        }

        Message = savedText;
    }

    private async Task BrowseRestaurantsAsync()
    {
        if (SelectedRestaurant is null)
        {
            Message = "Choose a donor from the sample list to browse it.";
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
