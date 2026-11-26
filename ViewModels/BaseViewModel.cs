using CommunityToolkit.Mvvm.ComponentModel;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Базовая модель представления с поддержкой валидации и уведомлений об изменениях.
/// </summary>
public abstract partial class BaseViewModel : ObservableValidator
{
    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    public virtual Task OnLoadedAsync() => Task.CompletedTask;
}
