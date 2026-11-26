using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Filters;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;
using Microsoft.Extensions.DependencyInjection;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления страницы заявок.
/// </summary>
public partial class RequestsViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IRequestService _requestService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReportService _reportService;
    private readonly IAuthService _authService;
    private readonly IDialogService _dialogService;
    private readonly IServiceProvider _serviceProvider;

    [ObservableProperty]
    private ObservableCollection<Request> _requests = [];

    [ObservableProperty]
    private Request? _selectedRequest;

    [ObservableProperty]
    private DateTime? _filterDateFrom;

    [ObservableProperty]
    private DateTime? _filterDateTo;

    [ObservableProperty]
    private RequestStatus? _filterStatus;

    [ObservableProperty]
    private Farm? _filterFarm;

    [ObservableProperty]
    private Company? _filterCompany;

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<Farm> _farms = [];

    [ObservableProperty]
    private ObservableCollection<Company> _companies = [];

    [ObservableProperty]
    private ObservableCollection<RequestStatus?> _statuses = [];

    [ObservableProperty]
    private bool _isEditing;

    [ObservableProperty]
    private RequestEditViewModel? _editViewModel;

    public RequestsViewModel(
        IRequestService requestService,
        IUnitOfWork unitOfWork,
        IReportService reportService,
        IAuthService authService,
        IDialogService dialogService,
        IServiceProvider serviceProvider)
    {
        _requestService = requestService;
        _unitOfWork = unitOfWork;
        _reportService = reportService;
        _authService = authService;
        _dialogService = dialogService;
        _serviceProvider = serviceProvider;
        Title = "Заявки";
    }

    public override async Task OnLoadedAsync()
    {
        await LoadFiltersAsync();
        await LoadRequestsAsync();
    }

    private async Task LoadFiltersAsync()
    {
        try
        {
            var farms = await _unitOfWork.Farms.GetAllAsync();
            var farmList = new List<Farm> { new() { Id = 0, Name = "Все хозяйства" } };
            farmList.AddRange(farms.OrderBy(f => f.Name));
            Farms = new ObservableCollection<Farm>(farmList);
            FilterFarm ??= farmList.FirstOrDefault();

            var companies = await _unitOfWork.Companies.GetAllAsync();
            var companyList = new List<Company> { new() { Id = 0, Name = "Все компании" } };
            companyList.AddRange(companies.OrderBy(c => c.Name));
            Companies = new ObservableCollection<Company>(companyList);
            FilterCompany ??= companyList.FirstOrDefault();

            var statusList = new List<RequestStatus?> { null };
            statusList.AddRange(Enum.GetValues<RequestStatus>().Cast<RequestStatus?>());
            Statuses = new ObservableCollection<RequestStatus?>(statusList);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке фильтров: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task LoadRequestsAsync()
    {
        try
        {
            IsBusy = true;
            var farmId = FilterFarm?.Id > 0 ? FilterFarm.Id : (int?)null;
            var companyId = FilterCompany?.Id > 0 ? FilterCompany.Id : (int?)null;
            var list = await _requestService.GetFilteredAsync(FilterDateFrom, FilterDateTo, FilterStatus, farmId, companyId, SearchText);
            Requests = new ObservableCollection<Request>(list);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке заявок: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task CreateRequestAsync()
    {
        try
        {
            var vm = _serviceProvider.GetRequiredService<RequestEditViewModel>();
            vm.Saved += OnEditSaved;
            vm.Cancelled += OnEditCancelled;
            await vm.LoadAsync(null);
            EditViewModel = vm;
            IsEditing = true;
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при открытии формы создания заявки: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task EditRequestAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для редактирования.");
            return;
        }
        await OpenEditAsync(SelectedRequest.Id);
    }

    [RelayCommand]
    private async Task OpenRequestAsync(Request? request)
    {
        if (request == null) return;
        await OpenEditAsync(request.Id);
    }

    private async Task OpenEditAsync(int requestId)
    {
        try
        {
            var vm = _serviceProvider.GetRequiredService<RequestEditViewModel>();
            vm.Saved += OnEditSaved;
            vm.Cancelled += OnEditCancelled;
            await vm.LoadAsync(requestId);
            EditViewModel = vm;
            IsEditing = true;
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при открытии заявки: {ex.Message}");
        }
    }

    private async void OnEditSaved()
    {
        if (EditViewModel != null)
        {
            EditViewModel.Saved -= OnEditSaved;
            EditViewModel.Cancelled -= OnEditCancelled;
        }
        IsEditing = false;
        EditViewModel = null;
        await LoadRequestsAsync();
    }

    private void OnEditCancelled()
    {
        if (EditViewModel != null)
        {
            EditViewModel.Saved -= OnEditSaved;
            EditViewModel.Cancelled -= OnEditCancelled;
        }
        IsEditing = false;
        EditViewModel = null;
    }

    [RelayCommand]
    private async Task DeleteRequestAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для удаления.");
            return;
        }

        if (!_dialogService.Confirm($"Удалить заявку {SelectedRequest.RequestNumber}?\nЭто действие необратимо.", "Удаление заявки"))
            return;

        try
        {
            IsBusy = true;
            await _requestService.DeleteAsync(SelectedRequest.Id);
            await LoadRequestsAsync();
            _dialogService.ShowInfo("Заявка удалена.");
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при удалении заявки: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ChangeStatusAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для смены статуса.");
            return;
        }

        try
        {
            var dialog = new Views.StatusChangeWindow(SelectedRequest.Status);
            dialog.Owner = System.Windows.Application.Current.MainWindow;
            if (dialog.ShowDialog() == true)
            {
                var newStatus = dialog.SelectedStatus;
                var comment = dialog.Comment;
                var userName = _authService.CurrentUser?.FullName ?? "Система";
                IsBusy = true;
                await _requestService.ChangeStatusAsync(SelectedRequest.Id, newStatus, userName, comment);
                await LoadRequestsAsync();
                _dialogService.ShowInfo("Статус заявки успешно изменён.");
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при смене статуса: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportToWordAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для экспорта в Word.");
            return;
        }

        try
        {
            var fileName = $"Заявка_{SelectedRequest.RequestNumber}.docx";
            var path = _dialogService.ShowSaveFileDialog("Документ Word (*.docx)|*.docx", fileName);
            if (string.IsNullOrWhiteSpace(path)) return;

            IsBusy = true;
            await _reportService.GenerateRequestWordAsync(SelectedRequest.Id, path);
            _dialogService.ShowInfo($"Word-отчёт успешно сформирован:\n{path}", "Экспорт");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при экспорте в Word: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ExportToExcelAsync()
    {
        try
        {
            var fileName = $"Заявки_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            var path = _dialogService.ShowSaveFileDialog("Книга Excel (*.xlsx)|*.xlsx", fileName);
            if (string.IsNullOrWhiteSpace(path)) return;

            var filter = new ReportFilter
            {
                DateFrom = FilterDateFrom,
                DateTo = FilterDateTo,
                Status = FilterStatus,
                FarmId = FilterFarm?.Id > 0 ? FilterFarm.Id : null,
                CompanyId = FilterCompany?.Id > 0 ? FilterCompany.Id : null
            };

            IsBusy = true;
            await _reportService.GenerateRequestsExcelAsync(filter, path);
            _dialogService.ShowInfo($"Excel-отчёт успешно сформирован:\n{path}", "Экспорт");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при экспорте в Excel: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ShowHistoryAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для просмотра истории.");
            return;
        }

        try
        {
            IsBusy = true;
            var history = await _requestService.GetHistoryAsync(SelectedRequest.Id);
            var dialog = new Views.HistoryWindow(SelectedRequest.RequestNumber, history);
            dialog.Owner = System.Windows.Application.Current.MainWindow;
            dialog.ShowDialog();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке истории: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        FilterDateFrom = null;
        FilterDateTo = null;
        FilterStatus = null;
        FilterFarm = Farms.FirstOrDefault();
        FilterCompany = Companies.FirstOrDefault();
        SearchText = string.Empty;
        _ = LoadRequestsAsync();
    }

    [RelayCommand]
    private void PrintRequest()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для печати.");
            return;
        }

        try
        {
            // Формируем временный Word-файл и открываем для печати
            var tempPath = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"Заявка_{SelectedRequest.RequestNumber}_{Guid.NewGuid():N}.docx");
            var task = _reportService.GenerateRequestWordAsync(SelectedRequest.Id, tempPath);
            task.ContinueWith(t =>
            {
                System.Windows.Application.Current.Dispatcher.Invoke(() =>
                {
                    if (t.IsFaulted)
                    {
                        _dialogService.ShowError($"Ошибка при подготовке к печати: {t.Exception?.InnerException?.Message}");
                        return;
                    }
                    Process.Start(new ProcessStartInfo(tempPath) { UseShellExecute = true, Verb = "print" });
                });
            });
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при печати: {ex.Message}");
        }
    }

    [RelayCommand]
    private async Task AttachFileAsync()
    {
        if (SelectedRequest == null)
        {
            _dialogService.ShowInfo("Выберите заявку для прикрепления файла.");
            return;
        }

        try
        {
            var filePath = _dialogService.ShowOpenFileDialog("Все файлы (*.*)|*.*|Изображения (*.jpg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf|Документы (*.docx;*.xlsx)|*.docx;*.xlsx");
            if (string.IsNullOrWhiteSpace(filePath))
                return;

            IsBusy = true;
            var storedPath = await _serviceProvider.GetRequiredService<IFileService>().SaveAttachmentAsync(filePath);
            var request = await _requestService.GetByIdAsync(SelectedRequest.Id);
            if (request != null)
            {
                request.AttachmentPath = storedPath;
                var userName = _authService.CurrentUser?.FullName ?? "Система";
                await _requestService.UpdateAsync(request, userName);
                await LoadRequestsAsync();
                _dialogService.ShowInfo("Файл успешно прикреплён к заявке.");
            }
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при прикреплении файла: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    public Task HandleNewAsync() => CreateRequestAsync();
    public Task HandleSaveAsync() => EditViewModel?.SaveCommand.CanExecute(null) == true ? EditViewModel.SaveCommand.ExecuteAsync(null) ?? Task.CompletedTask : Task.CompletedTask;
    public Task HandleSearchAsync() { /* Фокус на поиске обрабатывается во View */ return Task.CompletedTask; }
    public Task HandleDeleteAsync() => DeleteRequestAsync();
}
