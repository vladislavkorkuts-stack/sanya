using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class DetailsViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDialogService _dialogService;
    private int _editingId;

    [ObservableProperty] private ObservableCollection<DetailASE> _items = [];
    [ObservableProperty] private DetailASE? _selectedItem;
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _formTitle = "Добавление детали АСЕ";
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Код обязателен.")] private string _code = string.Empty;
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Наименование обязательно.")] private string _name = string.Empty;
    [ObservableProperty] private string? _category;
    [ObservableProperty] private string _validationSummary = string.Empty;

    public DetailsViewModel(IUnitOfWork unitOfWork, IDialogService dialogService)
    {
        _unitOfWork = unitOfWork;
        _dialogService = dialogService;
        Title = "Детали АСЕ";
    }

    public override async Task OnLoadedAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var list = await _unitOfWork.DetailsASE.GetAllAsync();
            Items = new ObservableCollection<DetailASE>(list.OrderBy(x => x.Code));
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при загрузке деталей: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Add()
    {
        _editingId = 0; IsEditMode = false; FormTitle = "Добавление детали АСЕ";
        Code = string.Empty; Name = string.Empty; Category = null;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите деталь для редактирования."); return; }
        _editingId = SelectedItem.Id; IsEditMode = true; FormTitle = "Редактирование детали АСЕ";
        Code = SelectedItem.Code; Name = SelectedItem.Name; Category = SelectedItem.Category;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ValidationSummary = string.Empty; ValidateAllProperties();
            var errors = new List<string>();
            var codeTrimmed = Code?.Trim() ?? string.Empty;
            var nameTrimmed = Name?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(codeTrimmed)) errors.Add("Код обязателен.");
            if (string.IsNullOrWhiteSpace(nameTrimmed)) errors.Add("Наименование обязательно.");
            if (!string.IsNullOrWhiteSpace(codeTrimmed))
            {
                var duplicate = await _unitOfWork.DetailsASE.AnyAsync(d => d.Code == codeTrimmed && d.Id != _editingId);
                if (duplicate) errors.Add("Деталь с таким кодом уже существует.");
            }
            if (errors.Count > 0) { ValidationSummary = string.Join("\n", errors); return; }

            IsBusy = true;
            if (IsEditMode)
            {
                var entity = await _unitOfWork.DetailsASE.GetByIdAsync(_editingId);
                if (entity == null) { _dialogService.ShowError("Деталь не найдена."); return; }
                entity.Code = codeTrimmed; entity.Name = nameTrimmed; entity.Category = Category?.Trim();
                _unitOfWork.DetailsASE.Update(entity);
            }
            else
            {
                await _unitOfWork.DetailsASE.AddAsync(new DetailASE { Code = codeTrimmed, Name = nameTrimmed, Category = Category?.Trim() });
            }
            await _unitOfWork.SaveChangesAsync();
            IsFormOpen = false;
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при сохранении детали: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private void Cancel() { IsFormOpen = false; ValidationSummary = string.Empty; }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите деталь для удаления."); return; }
        try
        {
            var hasRefs = await _unitOfWork.Requests.AnyAsync(r => r.DetailASEId == SelectedItem.Id);
            if (hasRefs) { _dialogService.ShowError("Невозможно удалить деталь: существуют связанные заявки."); return; }
            if (!_dialogService.Confirm($"Удалить деталь \"{SelectedItem.Code} - {SelectedItem.Name}\"?", "Удаление")) return;
            IsBusy = true;
            var entity = await _unitOfWork.DetailsASE.GetByIdAsync(SelectedItem.Id);
            if (entity != null) { _unitOfWork.DetailsASE.Delete(entity); await _unitOfWork.SaveChangesAsync(); }
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при удалении детали: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    public Task HandleNewAsync() { Add(); return Task.CompletedTask; }
    public Task HandleSaveAsync() => IsFormOpen ? SaveAsync() : Task.CompletedTask;
    public Task HandleSearchAsync() => Task.CompletedTask;
    public Task HandleDeleteAsync() => DeleteAsync();
}
