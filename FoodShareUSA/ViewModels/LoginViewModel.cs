using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using FoodShareUSA.Services;

namespace FoodShareUSA.ViewModels;

public sealed class LoginViewModel : INotifyPropertyChanged
{
    private readonly IAuthClientService authService;
    private string email = string.Empty;
    private string password = string.Empty;
    private string? message;
    private bool isBusy;

    public LoginViewModel(IAuthClientService authService)
    {
        this.authService = authService;
        LoginCommand = new Command(async () => await LoginAsync(), () => !IsBusy);
        NavigateToRegisterCommand = new Command(async () => await Shell.Current.GoToAsync("Register"));
        ForgotPasswordCommand = new Command(async () => await Shell.Current.GoToAsync("ForgotPassword"));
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
                ((Command)LoginCommand).ChangeCanExecute();
            }
        }
    }

    public ICommand LoginCommand { get; }

    public ICommand NavigateToRegisterCommand { get; }

    public ICommand ForgotPasswordCommand { get; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private async Task LoginAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        Message = null;

        try
        {
            var auth = await authService.LoginAsync(Email.Trim(), Password);
            if (auth is null)
            {
                Message = "Login failed. Check your credentials.";
                return;
            }

            Message = "Login successful.";
            var isGleaner = auth.Roles.Contains("Driver", StringComparer.OrdinalIgnoreCase)
                && !auth.Roles.Contains("Restaurant", StringComparer.OrdinalIgnoreCase);
            (Shell.Current as AppShell)?.ApplyRoles(auth.Roles);
            await Shell.Current.GoToAsync(isGleaner ? "//GleanerRequests" : "RestaurantList");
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
