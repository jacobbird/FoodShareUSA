using System.Collections.ObjectModel;

namespace FoodShareUSA.Models;

public sealed class MenuCategorySection(string name)
{
    public string Name { get; } = name;

    public ObservableCollection<MenuItem> Items { get; } = [];
}
