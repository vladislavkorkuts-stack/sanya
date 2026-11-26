using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления справочника компаний.
/// </summary>
public partial class CompaniesViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDialogService _dialogService;
    private int _editingId;

    [ObservableProperty] private ObservableCollection<Company> _items = [];
    [ObservableProperty] private Company? _selectedItem;
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _formTitle = "Добавление компании";

    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Наименование обязательно.")] private string _name = string.Empty;
    [ObservableProperty] private string? _address;
    [ObservableProperty] private string? _phone;
    [ObservableProperty] [NotifyDataErrorInfo] [EmailAddress(ErrorMessage = "Некорректный формат Email.")] private string? _email;
    [ObservableProperty] private string _validationSummary = string.Empty;

    public CompaniesViewModel(IUnitOfWork unitOfWork, IDialogService dialogService)
    {
        _unitOfWork = unitOfWork;
        _dialogService = dialogService;
        Title = "Компании";
    }

    public override async Task OnLoadedAsync() => await LoadAsync();

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var list = await _unitOfWork.Companies.GetAllAsync();
            Items = new ObservableCollection<Company>(list.OrderBy(x => x.Name));
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке компаний: {ex.Message}");
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Add()
    {
        _editingId = 0;
        IsEditMode = false;
        FormTitle = "Добавление компании";
        Name = string.Empty; Address = null; Phone = null; Email = null;
        ValidationSummary = string.Empty;
        ClearErrors();
        IsFormOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите компанию для редактирования."); return; }
        _editingId = SelectedItem.Id;
        IsEditMode = true;
        FormTitle = "Редактирование компании";
        Name = SelectedItem.Name;
        Address = SelectedItem.Address;
        Phone = SelectedItem.Phone;
        Email = SelectedItem.Email;
        ValidationSummary = string.Empty;
        ClearErrors();
        IsFormOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ValidationSummary = string.Empty;
            ValidateAllProperties();
            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(Name)) errors.Add("Наименование обязательно.");
            if (!string.IsNullOrWhiteSpace(Email))
            {
                var emailAttr = new EmailAddressAttribute();
                if (!emailAttr.IsValid(Email)) errors.Add("Некорректный формат Email.");
            }
            var nameTrimmed = Name?.Trim() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(nameTrimmed))
            {
                var duplicate = await _unitOfWork.Companies.AnyAsync(c => c.Name == nameTrimmed && c.Id != _editingId);
                if (duplicate) errors.Add("Компания с таким наименованием уже существует.");
            }
            if (errors.Count > 0) { ValidationSummary = string.Join("\n", errors); return; }

            IsBusy = true;
            if (IsEditMode)
            {
                var entity = await _unitOfWork.Companies.GetByIdAsync(_editingId);
                if (entity == null) { _dialogService.ShowError("Компания не найдена."); return; }
                entity.Name = nameTrimmed;
                entity.Address = Address?.Trim();
                entity.Phone = Phone?.Trim();
                entity.Email = Email?.Trim();
                _unitOfWork.Companies.Update(entity);
            }
            else
            {
                await _unitOfWork.Companies.AddAsync(new Company
                {
                    Name = nameTrimmed,
                    Address = Address?.Trim(),
                    Phone = Phone?.Trim(),
                    Email = Email?.Trim()
                });
            }
            await _unitOfWork.SaveChangesAsync();
            IsFormOpen = false;
            await LoadAsync();
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при сохранении компании: {ex.Message}");
        }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Cancel() { IsFormOpen = false; ValidationSummary = string.Empty; }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите компанию для удаления."); return; }
        try
        {
            var hasRefs = await _unitOfWork.Requests.AnyAsync(r => r.CompanyId == SelectedItem.Id);
            if (hasRefs) { _dialogService.ShowError("Невозможно удалить компанию: существуют связанные заявки."); return; }
            if (!_dialogService.Confirm($"Удалить компанию \"{SelectedItem.Name}\"?", "Удаление")) return;
            IsBusy = true;
            var entity = await _unitOfWork.Companies.GetByIdAsync(SelectedItem.Id);
            if (entity != null) { _unitOfWork.Companies.Delete(entity); await _unitOfWork.SaveChangesAsync(); }
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при удалении компании: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    public Task HandleNewAsync() { Add(); return Task.CompletedTask; }
    public Task HandleSaveAsync() => IsFormOpen ? SaveAsync() : Task.CompletedTask;
    public Task HandleSearchAsync() => Task.CompletedTask;
    public Task HandleDeleteAsync() => DeleteAsync();
}
