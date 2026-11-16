using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Models;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class DonorStatusViewModel : INotifyPropertyChanged
{
    private readonly IOrderWorkflowClient client;
    private bool isBusy;
    private string? message;
    private CancellationTokenSource? refreshCancellation;

    public DonorStatusViewModel(IOrderWorkflowClient client)
    {
        this.client = client;
        RefreshCommand = new Command(async () => await LoadAsync());
    }

    public ObservableCollection<OrderWorkflowDto> Orders { get; } = [];

    public ICommand RefreshCommand { get; }

    public string? Message { get => message; private set => SetProperty(ref message, value); }

    public bool IsBusy { get => isBusy; private set => SetProperty(ref isBusy, value); }

    public event PropertyChangedEventHandler? PropertyChanged;

    public async Task StartAsync()
    {
        await LoadAsync();
        refreshCancellation?.Cancel();
        refreshCancellation = new CancellationTokenSource();
        _ = RefreshLoopAsync(refreshCancellation.Token);
    }

    public void Stop() => refreshCancellation?.Cancel();

    private async Task RefreshLoopAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(10));
        try
        {
            while (await timer.WaitForNextTickAsync(cancellationToken))
            {
                await LoadAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            var orders = await client.GetRestaurantQueueAsync(cancellationToken);
            Orders.Clear();
            foreach (var order in orders.OrderByDescending(o => o.CreatedAt))
            {
                Orders.Add(order);
            }

            Message = null;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            Message = "Could not load your donor orders. Make sure you are logged in as a food donor.";
        }
        finally
        {
            IsBusy = false;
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
