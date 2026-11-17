using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Input;

namespace FoodShareUSA.Models;

public sealed class MenuCategorySection : INotifyPropertyChanged
{
    private bool isExpanded;

    public MenuCategorySection(string name)
    {
        Name = name;
        Items.CollectionChanged += (_, _) => Raise(nameof(Header));
        ToggleCommand = new Command(() => IsExpanded = !IsExpanded);
    }

    public string Name { get; }

    public ObservableCollection<MenuItem> Items { get; } = [];

    public ICommand ToggleCommand { get; }

    public bool IsExpanded
    {
        get => isExpanded;
        private set
        {
            if (isExpanded == value)
            {
                return;
            }

            isExpanded = value;
            Raise(nameof(IsExpanded));
            Raise(nameof(Header));
        }
    }

    public string Header => $"{(IsExpanded ? "▼" : "▶")}  {Name} ({Items.Count})";

    public event PropertyChangedEventHandler? PropertyChanged;

    private void Raise(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}