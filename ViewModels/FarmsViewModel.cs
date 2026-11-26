using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class FarmsViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDialogService _dialogService;
    private int _editingId;

    [ObservableProperty] private ObservableCollection<Farm> _items = [];
    [ObservableProperty] private Farm? _selectedItem;
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _formTitle = "Добавление хозяйства";
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Наименование обязательно.")] private string _name = string.Empty;
    [ObservableProperty] private string? _address;
    [ObservableProperty] private string? _contactPerson;
    [ObservableProperty] private string? _phone;
    [ObservableProperty] private string _validationSummary = string.Empty;

    public FarmsViewModel(IUnitOfWork unitOfWork, IDialogService dialogService)
    {
        _unitOfWork = unitOfWork;
        _dialogService = dialogService;
        Title = "Хозяйства";
    }

    public override async Task OnLoadedAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var list = await _unitOfWork.Farms.GetAllAsync();
            Items = new ObservableCollection<Farm>(list.OrderBy(x => x.Name));
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при загрузке хозяйств: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Add()
    {
        _editingId = 0; IsEditMode = false; FormTitle = "Добавление хозяйства";
        Name = string.Empty; Address = null; ContactPerson = null; Phone = null;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите хозяйство для редактирования."); return; }
        _editingId = SelectedItem.Id; IsEditMode = true; FormTitle = "Редактирование хозяйства";
        Name = SelectedItem.Name; Address = SelectedItem.Address; ContactPerson = SelectedItem.ContactPerson; Phone = SelectedItem.Phone;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ValidationSummary = string.Empty; ValidateAllProperties();
            var errors = new List<string>();
            var nameTrimmed = Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(nameTrimmed)) errors.Add("Наименование обязательно.");
            if (!string.IsNullOrWhiteSpace(nameTrimmed))
            {
                var duplicate = await _unitOfWork.Farms.AnyAsync(f => f.Name == nameTrimmed && f.Id != _editingId);
                if (duplicate) errors.Add("Хозяйство с таким наименованием уже существует.");
            }
            if (errors.Count > 0) { ValidationSummary = string.Join("\n", errors); return; }

            IsBusy = true;
            if (IsEditMode)
            {
                var entity = await _unitOfWork.Farms.GetByIdAsync(_editingId);
                if (entity == null) { _dialogService.ShowError("Хозяйство не найдено."); return; }
                entity.Name = nameTrimmed; entity.Address = Address?.Trim(); entity.ContactPerson = ContactPerson?.Trim(); entity.Phone = Phone?.Trim();
                _unitOfWork.Farms.Update(entity);
            }
            else
            {
                await _unitOfWork.Farms.AddAsync(new Farm { Name = nameTrimmed, Address = Address?.Trim(), ContactPerson = ContactPerson?.Trim(), Phone = Phone?.Trim() });
            }
            await _unitOfWork.SaveChangesAsync();
            IsFormOpen = false;
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при сохранении хозяйства: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private void Cancel() { IsFormOpen = false; ValidationSummary = string.Empty; }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите хозяйство для удаления."); return; }
        try
        {
            var hasRefs = await _unitOfWork.Requests.AnyAsync(r => r.FarmId == SelectedItem.Id);
            if (hasRefs) { _dialogService.ShowError("Невозможно удалить хозяйство: существуют связанные заявки."); return; }
            if (!_dialogService.Confirm($"Удалить хозяйство \"{SelectedItem.Name}\"?", "Удаление")) return;
            IsBusy = true;
            var entity = await _unitOfWork.Farms.GetByIdAsync(SelectedItem.Id);
            if (entity != null) { _unitOfWork.Farms.Delete(entity); await _unitOfWork.SaveChangesAsync(); }
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при удалении хозяйства: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    public Task HandleNewAsync() { Add(); return Task.CompletedTask; }
    public Task HandleSaveAsync() => IsFormOpen ? SaveAsync() : Task.CompletedTask;
    public Task HandleSearchAsync() => Task.CompletedTask;
    public Task HandleDeleteAsync() => DeleteAsync();
}
