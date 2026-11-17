using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class CrewsViewModel : INotifyPropertyChanged
{
    private readonly ICrewService crewService;
    private string newName = string.Empty;
    private string newMembers = string.Empty;
    private string? message;

    public CrewsViewModel(ICrewService crewService)
    {
        this.crewService = crewService;
        CreateCommand = new Command(async () => await CreateAsync());
        DeleteCommand = new Command<CrewDto>(async crew => await DeleteAsync(crew));
    }

    public ObservableCollection<CrewDto> Crews { get; } = [];

    public ICommand CreateCommand { get; }

    public ICommand DeleteCommand { get; }

    public string NewName { get => newName; set => SetProperty(ref newName, value); }

    public string NewMembers { get => newMembers; set => SetProperty(ref newMembers, value); }

    public string? Message { get => message; private set => SetProperty(ref message, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task LoadAsync()
    {
        try
        {
            var crews = await crewService.GetCrewsAsync();
            Crews.Clear();
            foreach (var crew in crews.OrderByDescending(c => c.CreatedAt))
            {
                Crews.Add(crew);
            }

            Message = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Message = "Could not load crews.";
        }
    }

    private async Task CreateAsync()
    {
        if (string.IsNullOrWhiteSpace(NewName))
        {
            Message = "Enter a crew name.";
            return;
        }

        var members = NewMembers.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        try
        {
            await crewService.CreateCrewAsync(NewName.Trim(), members);
            NewName = string.Empty;
            NewMembers = string.Empty;
            await LoadAsync();
        }
        catch (HttpRequestException ex)
        {
            Message = ex.Message;
        }
    }

    private async Task DeleteAsync(CrewDto? crew)
    {
        if (crew is null)
        {
            return;
        }

        try
        {
            await crewService.DeleteCrewAsync(crew.Id);
            await LoadAsync();
        }
        catch (HttpRequestException)
        {
            Message = "Only the gleaner who created a crew can delete it.";
        }
    }

    private void SetProperty<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}
