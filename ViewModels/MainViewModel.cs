using System.Windows.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления главного окна.
/// </summary>
public partial class MainViewModel : BaseViewModel
{
    private readonly IAuthService _authService;
    private readonly IRequestService _requestService;
    private readonly IDialogService _dialogService;
    private readonly IServiceProvider _serviceProvider;
    private readonly DispatcherTimer _timer;

    [ObservableProperty]
    private BaseViewModel? _currentViewModel;

    [ObservableProperty]
    private string _currentUserName = string.Empty;

    [ObservableProperty]
    private string _currentUserRole = string.Empty;

    [ObservableProperty]
    private string _currentDateTime = string.Empty;

    [ObservableProperty]
    private int _inWorkCount;

    [ObservableProperty]
    private string _selectedMenuKey = "Dashboard";

    public bool IsAdmin => _authService.IsInRole(UserRole.Admin);

    public event Action? LogoutRequested;

    public MainViewModel(
        IAuthService authService,
        IRequestService requestService,
        IDialogService dialogService,
        IServiceProvider serviceProvider)
    {
        _authService = authService;
        _requestService = requestService;
        _dialogService = dialogService;
        _serviceProvider = serviceProvider;

        Title = "ОАО \"Гомсельмаш\" — Гарантийное обслуживание";

        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => CurrentDateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
        _timer.Start();
        CurrentDateTime = DateTime.Now.ToString("dd.MM.yyyy HH:mm:ss");
    }

    public async Task InitializeAsync()
    {
        if (_authService.CurrentUser != null)
        {
            CurrentUserName = _authService.CurrentUser.FullName;
            CurrentUserRole = _authService.CurrentUser.Role.ToDisplayName();
        }

        await RefreshStatusAsync();
        await NavigateToDashboard();
    }

    public async Task RefreshStatusAsync()
    {
        try
        {
            InWorkCount = await _requestService.GetCountByStatusAsync(RequestStatus.InWork);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Не удалось обновить статусную информацию: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task NavigateToDashboard()
    {
        SelectedMenuKey = "Dashboard";
        await NavigateToAsync<DashboardViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToRequests()
    {
        SelectedMenuKey = "Requests";
        await NavigateToAsync<RequestsViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToCompanies()
    {
        SelectedMenuKey = "Companies";
        await NavigateToAsync<CompaniesViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToFarms()
    {
        SelectedMenuKey = "Farms";
        await NavigateToAsync<FarmsViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToDetails()
    {
        SelectedMenuKey = "Details";
        await NavigateToAsync<DetailsViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToEmployees()
    {
        SelectedMenuKey = "Employees";
        await NavigateToAsync<RIOEmployeesViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToUsers()
    {
        if (!IsAdmin)
        {
            _dialogService.ShowError("Раздел \"Пользователи\" доступен только администратору.");
            return;
        }
        SelectedMenuKey = "Users";
        await NavigateToAsync<UsersViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToReports()
    {
        SelectedMenuKey = "Reports";
        await NavigateToAsync<ReportsViewModel>();
    }

    [RelayCommand]
    private async Task NavigateToSettings()
    {
        SelectedMenuKey = "Settings";
        await NavigateToAsync<SettingsViewModel>();
    }

    [RelayCommand]
    private void Logout()
    {
        if (_dialogService.Confirm("Вы действительно хотите выйти из системы?", "Выход"))
        {
            _timer.Stop();
            _authService.Logout();
            LogoutRequested?.Invoke();
        }
    }

    [RelayCommand]
    private async Task RefreshCurrent()
    {
        await RefreshStatusAsync();
        if (CurrentViewModel != null)
            await CurrentViewModel.OnLoadedAsync();
    }

    private async Task NavigateToAsync<TViewModel>() where TViewModel : BaseViewModel
    {
        try
        {
            IsBusy = true;
            var viewModel = _serviceProvider.GetRequiredService<TViewModel>();
            CurrentViewModel = viewModel;
            await viewModel.OnLoadedAsync();
            await RefreshStatusAsync();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при переходе на страницу: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
