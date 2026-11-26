using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;
using MaterialDesignThemes.Wpf;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class SettingsViewModel : BaseViewModel
{
    private readonly IBackupService _backupService;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private bool _isDarkTheme;

    [ObservableProperty]
    private string _appVersion = "1.0.0";

    [ObservableProperty]
    private string _lastBackupPath = string.Empty;

    public SettingsViewModel(IBackupService backupService, IDialogService dialogService)
    {
        _backupService = backupService;
        _dialogService = dialogService;
        Title = "Настройки";

        try
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();
            IsDarkTheme = theme.GetBaseTheme() == BaseTheme.Dark;
        }
        catch
        {
            IsDarkTheme = false;
        }

        var version = typeof(SettingsViewModel).Assembly.GetName().Version;
        if (version != null)
            AppVersion = $"{version.Major}.{version.Minor}.{version.Build}";
    }

    partial void OnIsDarkThemeChanged(bool value)
    {
        try
        {
            var paletteHelper = new PaletteHelper();
            var theme = paletteHelper.GetTheme();
            theme.SetBaseTheme(value ? BaseTheme.Dark : BaseTheme.Light);
            paletteHelper.SetTheme(theme);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при переключении темы: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task CreateBackupAsync()
    {
        try
        {
            var folder = _dialogService.ShowFolderBrowserDialog("Выберите папку для сохранения резервной копии БД");
            if (string.IsNullOrWhiteSpace(folder))
                return;

            IsBusy = true;
            var path = await _backupService.CreateBackupAsync(folder);
            LastBackupPath = path;
            _dialogService.ShowInfo($"Резервная копия успешно создана:\n{path}", "Резервное копирование");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при создании резервной копии:\n{ex.Message}\n\nУбедитесь, что SQL Server имеет права записи в выбранную папку и что используется локальный экземпляр SQL Server.");
        }
        finally
        {
            IsBusy = false;
        }
    }
}
