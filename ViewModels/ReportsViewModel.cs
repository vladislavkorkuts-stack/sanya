using System.Collections.ObjectModel;
using System.Diagnostics;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Filters;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class ReportsViewModel : BaseViewModel
{
    private readonly IRequestService _requestService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReportService _reportService;
    private readonly IDialogService _dialogService;

    [ObservableProperty] private DateTime? _dateFrom = new DateTime(DateTime.Now.Year, 1, 1);
    [ObservableProperty] private DateTime? _dateTo = DateTime.Today;
    [ObservableProperty] private RequestStatus? _selectedStatus;
    [ObservableProperty] private Farm? _selectedFarm;
    [ObservableProperty] private Company? _selectedCompany;
    [ObservableProperty] private ObservableCollection<RequestStatus?> _statuses = [];
    [ObservableProperty] private ObservableCollection<Farm> _farms = [];
    [ObservableProperty] private ObservableCollection<Company> _companies = [];
    [ObservableProperty] private ObservableCollection<Request> _previewRequests = [];
    [ObservableProperty] private int _totalCount;
    [ObservableProperty] private int _completedCount;
    [ObservableProperty] private double _completionPercent;
    [ObservableProperty] private double _averageDays;

    public ReportsViewModel(IRequestService requestService, IUnitOfWork unitOfWork, IReportService reportService, IDialogService dialogService)
    {
        _requestService = requestService;
        _unitOfWork = unitOfWork;
        _reportService = reportService;
        _dialogService = dialogService;
        Title = "Отчёты";
    }

    public override async Task OnLoadedAsync()
    {
        await LoadFiltersAsync();
        await RefreshPreviewAsync();
    }

    private async Task LoadFiltersAsync()
    {
        try
        {
            var statuses = new List<RequestStatus?> { null };
            statuses.AddRange(Enum.GetValues<RequestStatus>().Cast<RequestStatus?>());
            Statuses = new ObservableCollection<RequestStatus?>(statuses);

            var farms = await _unitOfWork.Farms.GetAllAsync();
            var farmList = new List<Farm> { new() { Id = 0, Name = "Все хозяйства" } };
            farmList.AddRange(farms.OrderBy(f => f.Name));
            Farms = new ObservableCollection<Farm>(farmList);
            SelectedFarm = farmList.FirstOrDefault();

            var companies = await _unitOfWork.Companies.GetAllAsync();
            var companyList = new List<Company> { new() { Id = 0, Name = "Все компании" } };
            companyList.AddRange(companies.OrderBy(c => c.Name));
            Companies = new ObservableCollection<Company>(companyList);
            SelectedCompany = companyList.FirstOrDefault();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка загрузки фильтров: {ex.Message}"); }
    }

    [RelayCommand]
    private async Task RefreshPreviewAsync()
    {
        try
        {
            IsBusy = true;
            var farmId = SelectedFarm?.Id > 0 ? SelectedFarm.Id : (int?)null;
            var companyId = SelectedCompany?.Id > 0 ? SelectedCompany.Id : (int?)null;
            var list = await _requestService.GetFilteredAsync(DateFrom, DateTo, SelectedStatus, farmId, companyId, null);
            PreviewRequests = new ObservableCollection<Request>(list);

            TotalCount = list.Count;
            CompletedCount = list.Count(r => r.Status == RequestStatus.Completed);
            CompletionPercent = TotalCount == 0 ? 0 : (double)CompletedCount / TotalCount * 100.0;
            var completedWithDates = list.Where(r => r.Status == RequestStatus.Completed && r.EliminationDate.HasValue).ToList();
            AverageDays = completedWithDates.Count == 0 ? 0 : completedWithDates.Average(r => (r.EliminationDate!.Value - r.FailureDate).TotalDays);
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка формирования предпросмотра: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportWordAsync()
    {
        try
        {
            if (PreviewRequests.Count == 0)
            {
                _dialogService.ShowInfo("Нет заявок для экспорта. Сначала сформируйте предпросмотр.");
                return;
            }

            // Экспорт в Word: если выбрана одна заявка в предпросмотре - экспортируем её, иначе предлагаем выбрать
            var request = PreviewRequests.First();
            if (PreviewRequests.Count > 1)
            {
                _dialogService.ShowInfo("Для экспорта в Word выберите конкретную заявку в разделе \"Заявки\" и используйте кнопку \"Экспорт в Word\". Здесь будет экспортирована первая заявка из предпросмотра.");
            }

            var fileName = $"Заявка_{request.RequestNumber}.docx";
            var path = _dialogService.ShowSaveFileDialog("Документ Word (*.docx)|*.docx", fileName);
            if (string.IsNullOrWhiteSpace(path)) return;

            IsBusy = true;
            await _reportService.GenerateRequestWordAsync(request.Id, path);
            _dialogService.ShowInfo($"Word-отчёт сформирован:\n{path}");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при экспорте в Word: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private async Task ExportExcelAsync()
    {
        try
        {
            var fileName = $"Отчёт_заявки_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";
            var path = _dialogService.ShowSaveFileDialog("Книга Excel (*.xlsx)|*.xlsx", fileName);
            if (string.IsNullOrWhiteSpace(path)) return;

            var filter = new ReportFilter
            {
                DateFrom = DateFrom,
                DateTo = DateTo,
                Status = SelectedStatus,
                FarmId = SelectedFarm?.Id > 0 ? SelectedFarm.Id : null,
                CompanyId = SelectedCompany?.Id > 0 ? SelectedCompany.Id : null
            };

            IsBusy = true;
            await _reportService.GenerateRequestsExcelAsync(filter, path);
            _dialogService.ShowInfo($"Excel-отчёт сформирован:\n{path}");
            Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при экспорте в Excel: {ex.Message}"); }
        finally { IsBusy = false; }
    }
}
