using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace FoodShareUSA.ViewModels;

public sealed class CartViewModel : INotifyPropertyChanged
{
    private string title = "Your Cart";
    private string description = "Review the food you have selected for pickup.";
    private string emptyMessage = "Your cart is empty";
    private string browseMessage = "Browse restaurants to find available food donations.";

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

    public string EmptyMessage
    {
        get => emptyMessage;
        set => SetProperty(ref emptyMessage, value);
    }

    public string BrowseMessage
    {
        get => browseMessage;
        set => SetProperty(ref browseMessage, value);
    }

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
