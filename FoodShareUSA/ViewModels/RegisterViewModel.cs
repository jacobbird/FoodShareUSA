using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class RegisterViewModel : INotifyPropertyChanged
{
    private readonly IAuthClientService authService;
    private string email = string.Empty;
    private string password = string.Empty;
    private string displayName = string.Empty;
    private string? message;
    private bool isBusy;

    public RegisterViewModel(IAuthClientService authService)
    {
        this.authService = authService;
        RegisterCommand = new Command(async () => await RegisterAsync(), () => !IsBusy);
        BackToLoginCommand = new Command(async () => await Shell.Current.GoToAsync(".."));
    }

    public string Email
    {
        get => email;
        set => SetProperty(ref email, value);
    }

    public string Password
    {
        get => password;
        set => SetProperty(ref password, value);
    }

    public string DisplayName
    {
        get => displayName;
        set => SetProperty(ref displayName, value);
    }

    public string? Message
    {
        get => message;
        private set => SetProperty(ref message, value);
    }

    public bool IsBusy
    {
        get => isBusy;
        private set
        {
            if (SetProperty(ref isBusy, value))
            {
                ((Command)RegisterCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand RegisterCommand { get; }

    public ICommand BackToLoginCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task RegisterAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Message = null;

        try
        {
            var result = await authService.RegisterAsync(Email.Trim(), Password, DisplayName.Trim());
            if (result is null)
            {
                Message = "Registration failed.";
                return;
            }

            Message = "Registration successful. Redirecting to login...";
            await Task.Delay(750);
            await Shell.Current.GoToAsync("..");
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
