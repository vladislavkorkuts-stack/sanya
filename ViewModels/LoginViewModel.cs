using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления окна авторизации.
/// </summary>
public partial class LoginViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private string _login = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _errorText = string.Empty;

    public bool LoginSucceeded { get; private set; }

    public event Action? LoginCompleted;

    public LoginViewModel(IAuthService authService, IDialogService dialogService)
    {
        _authService = authService;
        _dialogService = dialogService;
        Title = "Авторизация";
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        try
        {
            ErrorText = string.Empty;

            if (string.IsNullOrWhiteSpace(Login))
            {
                ErrorText = "Введите логин.";
                return;
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                ErrorText = "Введите пароль.";
                return;
            }

            IsBusy = true;
            var user = await _authService.LoginAsync(Login.Trim(), Password);

            if (user == null)
            {
                ErrorText = "Неверный логин или пароль, либо учётная запись отключена.";
                return;
            }

            LoginSucceeded = true;
            LoginCompleted?.Invoke();
        }
        catch (Exception ex)
        {
            ErrorText = $"Ошибка авторизации: {ex.Message}";
            _dialogService.ShowError($"Ошибка при входе в систему:\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
