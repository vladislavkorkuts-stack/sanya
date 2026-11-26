using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class RIOEmployeesViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDialogService _dialogService;
    private int _editingId;

    [ObservableProperty] private ObservableCollection<RIOEmployee> _items = [];
    [ObservableProperty] private RIOEmployee? _selectedItem;
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _formTitle = "Добавление сотрудника РИО";
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Табельный номер обязателен.")] private string _tabNumber = string.Empty;
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "ФИО обязательно.")] private string _fullName = string.Empty;
    [ObservableProperty] private string? _position;
    [ObservableProperty] private string? _phone;
    [ObservableProperty] private string _validationSummary = string.Empty;

    public RIOEmployeesViewModel(IUnitOfWork unitOfWork, IDialogService dialogService)
    {
        _unitOfWork = unitOfWork;
        _dialogService = dialogService;
        Title = "Сотрудники РИО";
    }

    public override async Task OnLoadedAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var list = await _unitOfWork.RIOEmployees.GetAllAsync();
            Items = new ObservableCollection<RIOEmployee>(list.OrderBy(x => x.FullName));
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при загрузке сотрудников: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Add()
    {
        _editingId = 0; IsEditMode = false; FormTitle = "Добавление сотрудника РИО";
        TabNumber = string.Empty; FullName = string.Empty; Position = null; Phone = null;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите сотрудника для редактирования."); return; }
        _editingId = SelectedItem.Id; IsEditMode = true; FormTitle = "Редактирование сотрудника РИО";
        TabNumber = SelectedItem.TabNumber; FullName = SelectedItem.FullName; Position = SelectedItem.Position; Phone = SelectedItem.Phone;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ValidationSummary = string.Empty; ValidateAllProperties();
            var errors = new List<string>();
            var tabTrimmed = TabNumber?.Trim() ?? string.Empty;
            var nameTrimmed = FullName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(tabTrimmed)) errors.Add("Табельный номер обязателен.");
            if (string.IsNullOrWhiteSpace(nameTrimmed)) errors.Add("ФИО обязательно.");
            if (!string.IsNullOrWhiteSpace(tabTrimmed))
            {
                var duplicate = await _unitOfWork.RIOEmployees.AnyAsync(e => e.TabNumber == tabTrimmed && e.Id != _editingId);
                if (duplicate) errors.Add("Сотрудник с таким табельным номером уже существует.");
            }
            if (errors.Count > 0) { ValidationSummary = string.Join("\n", errors); return; }

            IsBusy = true;
            if (IsEditMode)
            {
                var entity = await _unitOfWork.RIOEmployees.GetByIdAsync(_editingId);
                if (entity == null) { _dialogService.ShowError("Сотрудник не найден."); return; }
                entity.TabNumber = tabTrimmed; entity.FullName = nameTrimmed; entity.Position = Position?.Trim(); entity.Phone = Phone?.Trim();
                _unitOfWork.RIOEmployees.Update(entity);
            }
            else
            {
                await _unitOfWork.RIOEmployees.AddAsync(new RIOEmployee { TabNumber = tabTrimmed, FullName = nameTrimmed, Position = Position?.Trim(), Phone = Phone?.Trim() });
            }
            await _unitOfWork.SaveChangesAsync();
            IsFormOpen = false;
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при сохранении сотрудника: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private void Cancel() { IsFormOpen = false; ValidationSummary = string.Empty; }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите сотрудника для удаления."); return; }
        try
        {
            var hasRefs = await _unitOfWork.Requests.AnyAsync(r => r.RIOEmployeeId == SelectedItem.Id);
            if (hasRefs) { _dialogService.ShowError("Невозможно удалить сотрудника: существуют связанные заявки."); return; }
            if (!_dialogService.Confirm($"Удалить сотрудника \"{SelectedItem.FullName}\"?", "Удаление")) return;
            IsBusy = true;
            var entity = await _unitOfWork.RIOEmployees.GetByIdAsync(SelectedItem.Id);
            if (entity != null) { _unitOfWork.RIOEmployees.Delete(entity); await _unitOfWork.SaveChangesAsync(); }
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при удалении сотрудника: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    public Task HandleNewAsync() { Add(); return Task.CompletedTask; }
    public Task HandleSaveAsync() => IsFormOpen ? SaveAsync() : Task.CompletedTask;
    public Task HandleSearchAsync() => Task.CompletedTask;
    public Task HandleDeleteAsync() => DeleteAsync();
}
