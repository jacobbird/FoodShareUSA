using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;

namespace FoodShareUSA.ViewModels;

public sealed class HomeViewModel : INotifyPropertyChanged
{
    private string title = "Welcome to FoodShareUSA";
    private string description = "Find and share food with your community.";

    public HomeViewModel()
    {
        SchedulePickupCommand = new Command(async () => await Shell.Current.GoToAsync("//SchedulePickup"));
    }

    public string Title
    {
        get => title;
        set => SetProperty(ref title, value);
    }

    public string Description
    {
        get => description;
        set => SetProperty(ref description, value);
    }

    public ICommand SchedulePickupCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void SetProperty(ref string field, string value, [CallerMemberName] string? propertyName = null)
    {
        if (field == value)
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
