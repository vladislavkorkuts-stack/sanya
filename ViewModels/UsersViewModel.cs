using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

public partial class UsersViewModel : BaseViewModel, IKeyboardShortcutHandler
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuthService _authService;
    private readonly IDialogService _dialogService;
    private int _editingId;

    [ObservableProperty] private ObservableCollection<User> _items = [];
    [ObservableProperty] private User? _selectedItem;
    [ObservableProperty] private bool _isFormOpen;
    [ObservableProperty] private bool _isEditMode;
    [ObservableProperty] private string _formTitle = "Добавление пользователя";

    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "Логин обязателен.")] private string _login = string.Empty;
    [ObservableProperty] private string _password = string.Empty;
    [ObservableProperty] [NotifyDataErrorInfo] [Required(ErrorMessage = "ФИО обязательно.")] private string _fullName = string.Empty;
    [ObservableProperty] private UserRole _selectedRole = UserRole.Operator;
    [ObservableProperty] private bool _isActive = true;
    [ObservableProperty] private ObservableCollection<UserRole> _roles = new(Enum.GetValues<UserRole>());
    [ObservableProperty] private string _validationSummary = string.Empty;

    public UsersViewModel(IUnitOfWork unitOfWork, IAuthService authService, IDialogService dialogService)
    {
        _unitOfWork = unitOfWork;
        _authService = authService;
        _dialogService = dialogService;
        Title = "Пользователи";
    }

    public override async Task OnLoadedAsync()
    {
        if (!_authService.IsInRole(UserRole.Admin))
        {
            _dialogService.ShowError("Доступ к разделу \"Пользователи\" разрешён только администратору.");
            return;
        }
        await LoadAsync();
    }

    [RelayCommand]
    private async Task LoadAsync()
    {
        try
        {
            IsBusy = true;
            var list = await _unitOfWork.Users.GetAllAsync();
            Items = new ObservableCollection<User>(list.OrderBy(u => u.FullName));
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при загрузке пользователей: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand]
    private void Add()
    {
        _editingId = 0; IsEditMode = false; FormTitle = "Добавление пользователя";
        Login = string.Empty; Password = string.Empty; FullName = string.Empty;
        SelectedRole = UserRole.Operator; IsActive = true;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private void Edit()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите пользователя для редактирования."); return; }
        _editingId = SelectedItem.Id; IsEditMode = true; FormTitle = "Редактирование пользователя";
        Login = SelectedItem.Login; Password = string.Empty; FullName = SelectedItem.FullName;
        SelectedRole = SelectedItem.Role; IsActive = SelectedItem.IsActive;
        ValidationSummary = string.Empty; ClearErrors(); IsFormOpen = true;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ValidationSummary = string.Empty; ValidateAllProperties();
            var errors = new List<string>();
            var loginTrimmed = Login?.Trim() ?? string.Empty;
            var fullNameTrimmed = FullName?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(loginTrimmed)) errors.Add("Логин обязателен.");
            if (string.IsNullOrWhiteSpace(fullNameTrimmed)) errors.Add("ФИО обязательно.");
            if (!IsEditMode && string.IsNullOrWhiteSpace(Password)) errors.Add("Пароль обязателен для нового пользователя.");
            if (!string.IsNullOrWhiteSpace(Password) && Password.Length < 6) errors.Add("Пароль должен содержать минимум 6 символов.");

            if (!string.IsNullOrWhiteSpace(loginTrimmed))
            {
                var duplicate = await _unitOfWork.Users.AnyAsync(u => u.Login == loginTrimmed && u.Id != _editingId);
                if (duplicate) errors.Add("Пользователь с таким логином уже существует.");
            }
            if (errors.Count > 0) { ValidationSummary = string.Join("\n", errors); return; }

            IsBusy = true;
            if (IsEditMode)
            {
                var entity = await _unitOfWork.Users.GetByIdAsync(_editingId);
                if (entity == null) { _dialogService.ShowError("Пользователь не найден."); return; }
                entity.Login = loginTrimmed;
                entity.FullName = fullNameTrimmed;
                entity.Role = SelectedRole;
                entity.IsActive = IsActive;
                if (!string.IsNullOrWhiteSpace(Password))
                    entity.PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password);
                _unitOfWork.Users.Update(entity);
            }
            else
            {
                await _unitOfWork.Users.AddAsync(new User
                {
                    Login = loginTrimmed,
                    PasswordHash = BCrypt.Net.BCrypt.HashPassword(Password),
                    FullName = fullNameTrimmed,
                    Role = SelectedRole,
                    IsActive = IsActive
                });
            }
            await _unitOfWork.SaveChangesAsync();
            IsFormOpen = false;
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при сохранении пользователя: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    [RelayCommand] private void Cancel() { IsFormOpen = false; ValidationSummary = string.Empty; }

    [RelayCommand]
    private async Task DeleteAsync()
    {
        if (SelectedItem == null) { _dialogService.ShowInfo("Выберите пользователя для удаления."); return; }
        if (_authService.CurrentUser?.Id == SelectedItem.Id)
        {
            _dialogService.ShowError("Нельзя удалить текущего пользователя.");
            return;
        }
        try
        {
            var hasRefs = await _unitOfWork.Requests.AnyAsync(r => r.RegisteredById == SelectedItem.Id);
            if (hasRefs) { _dialogService.ShowError("Невозможно удалить пользователя: существуют связанные заявки."); return; }
            if (!_dialogService.Confirm($"Удалить пользователя \"{SelectedItem.FullName}\"?", "Удаление")) return;
            IsBusy = true;
            var entity = await _unitOfWork.Users.GetByIdAsync(SelectedItem.Id);
            if (entity != null) { _unitOfWork.Users.Delete(entity); await _unitOfWork.SaveChangesAsync(); }
            await LoadAsync();
        }
        catch (Exception ex) { _dialogService.ShowError($"Ошибка при удалении пользователя: {ex.Message}"); }
        finally { IsBusy = false; }
    }

    public Task HandleNewAsync() { Add(); return Task.CompletedTask; }
    public Task HandleSaveAsync() => IsFormOpen ? SaveAsync() : Task.CompletedTask;
    public Task HandleSearchAsync() => Task.CompletedTask;
    public Task HandleDeleteAsync() => DeleteAsync();
}
