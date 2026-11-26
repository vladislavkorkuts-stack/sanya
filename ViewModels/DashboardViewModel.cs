using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;
using LiveChartsCore;
using LiveChartsCore.SkiaSharpView;
using LiveChartsCore.SkiaSharpView.Painting;
using SkiaSharp;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления дашборда.
/// </summary>
public partial class DashboardViewModel : BaseViewModel
{
    private readonly IRequestService _requestService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDialogService _dialogService;

    [ObservableProperty]
    private int _totalRequests;

    [ObservableProperty]
    private int _inWorkRequests;

    [ObservableProperty]
    private int _completedRequests;

    [ObservableProperty]
    private int _rejectedRequests;

    [ObservableProperty]
    private ISeries[] _monthlySeries = [];

    [ObservableProperty]
    private Axis[] _monthlyXAxes = [];

    [ObservableProperty]
    private Axis[] _monthlyYAxes = [];

    [ObservableProperty]
    private ISeries[] _statusSeries = [];

    [ObservableProperty]
    private ObservableCollection<FarmStatItem> _topFarms = [];

    public DashboardViewModel(IRequestService requestService, IUnitOfWork unitOfWork, IDialogService dialogService)
    {
        _requestService = requestService;
        _unitOfWork = unitOfWork;
        _dialogService = dialogService;
        Title = "Дашборд";
    }

    public override async Task OnLoadedAsync()
    {
        await LoadDashboardAsync();
    }

    [RelayCommand]
    private async Task LoadDashboardAsync()
    {
        try
        {
            IsBusy = true;

            var allRequests = await _requestService.GetAllAsync();

            TotalRequests = allRequests.Count;
            InWorkRequests = allRequests.Count(r => r.Status == RequestStatus.InWork);
            CompletedRequests = allRequests.Count(r => r.Status == RequestStatus.Completed);
            RejectedRequests = allRequests.Count(r => r.Status == RequestStatus.Rejected);

            BuildMonthlyChart(allRequests);
            BuildStatusChart(allRequests);
            BuildTopFarms(allRequests);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке дашборда: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void BuildMonthlyChart(List<Domain.Entities.Request> requests)
    {
        var currentYear = DateTime.Now.Year;
        var months = Enumerable.Range(1, 12).ToArray();
        var labels = new[] { "Янв", "Фев", "Мар", "Апр", "Май", "Июн", "Июл", "Авг", "Сен", "Окт", "Ноя", "Дек" };

        var counts = months.Select(m => requests.Count(r => r.RegistrationDate.Year == currentYear && r.RegistrationDate.Month == m)).ToArray();

        MonthlySeries =
        [
            new LineSeries<int>
            {
                Name = $"Заявки {currentYear}",
                Values = counts,
                Fill = new SolidColorPaint(SKColors.CornflowerBlue.WithAlpha(60)),
                Stroke = new SolidColorPaint(SKColors.CornflowerBlue) { StrokeThickness = 3 },
                GeometrySize = 10,
                GeometryStroke = new SolidColorPaint(SKColors.CornflowerBlue) { StrokeThickness = 2 }
            }
        ];

        MonthlyXAxes =
        [
            new Axis
            {
                Labels = labels,
                LabelsRotation = 0,
                TextSize = 12
            }
        ];

        MonthlyYAxes =
        [
            new Axis
            {
                MinLimit = 0,
                MinStep = 1,
                TextSize = 12,
                Labeler = value => value.ToString("0")
            }
        ];
    }

    private void BuildStatusChart(List<Domain.Entities.Request> requests)
    {
        var statusData = new (RequestStatus Status, SKColor Color)[]
        {
            (RequestStatus.New, SKColor.Parse("#2196F3")),
            (RequestStatus.InWork, SKColor.Parse("#FF9800")),
            (RequestStatus.Approved, SKColor.Parse("#4CAF50")),
            (RequestStatus.Rejected, SKColor.Parse("#F44336")),
            (RequestStatus.Completed, SKColor.Parse("#9E9E9E"))
        };

        var series = new List<ISeries>();
        foreach (var (status, color) in statusData)
        {
            var count = requests.Count(r => r.Status == status);
            if (count > 0)
            {
                series.Add(new PieSeries<int>
                {
                    Name = status.ToDisplayName(),
                    Values = [count],
                    Fill = new SolidColorPaint(color),
                    DataLabelsSize = 12,
                    DataLabelsPaint = new SolidColorPaint(SKColors.White),
                    DataLabelsPosition = LiveChartsCore.Measure.PolarLabelsPosition.Middle
                });
            }
        }

        if (series.Count == 0)
        {
            series.Add(new PieSeries<int>
            {
                Name = "Нет данных",
                Values = [1],
                Fill = new SolidColorPaint(SKColors.LightGray)
            });
        }

        StatusSeries = series.ToArray();
    }

    private void BuildTopFarms(List<Domain.Entities.Request> requests)
    {
        var top = requests
            .Where(r => r.Farm != null)
            .GroupBy(r => r.Farm!.Name)
            .Select(g => new FarmStatItem { FarmName = g.Key, RequestCount = g.Count() })
            .OrderByDescending(x => x.RequestCount)
            .Take(5)
            .ToList();

        TopFarms = new ObservableCollection<FarmStatItem>(top);
    }
}

public class FarmStatItem
{
    public string FarmName { get; set; } = string.Empty;
    public int RequestCount { get; set; }
}
