using System.Collections.ObjectModel;
using System.ComponentModel.DataAnnotations;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GomselmashWarranty.Domain.Entities;
using GomselmashWarranty.Domain.Enums;
using GomselmashWarranty.Domain.Interfaces;
using GomselmashWarranty.WPF.Services;

namespace GomselmashWarranty.WPF.ViewModels;

/// <summary>
/// Модель представления формы создания/редактирования заявки.
/// </summary>
public partial class RequestEditViewModel : BaseViewModel
{
    private readonly IRequestService _requestService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IAuthService _authService;
    private readonly IFileService _fileService;
    private readonly IDialogService _dialogService;

    private int _requestId;
    private bool _isEditMode;

    [ObservableProperty]
    private string _requestNumber = string.Empty;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Дата неисправности обязательна.")]
    private DateTime? _failureDate = DateTime.Today;

    [ObservableProperty]
    private DateTime _registrationDate = DateTime.Now;

    [ObservableProperty]
    private ObservableCollection<Farm> _farms = [];

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Выберите хозяйство.")]
    private Farm? _selectedFarm;

    [ObservableProperty]
    private ObservableCollection<Company> _companies = [];

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Выберите компанию.")]
    private Company? _selectedCompany;

    [ObservableProperty]
    private ObservableCollection<DetailASE> _details = [];

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Выберите деталь АСЕ.")]
    private DetailASE? _selectedDetail;

    [ObservableProperty]
    private ObservableCollection<RIOEmployee> _employees = [];

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Выберите сотрудника РИО.")]
    private RIOEmployee? _selectedEmployee;

    [ObservableProperty]
    [NotifyDataErrorInfo]
    [Required(ErrorMessage = "Описание неисправности обязательно.")]
    [MinLength(10, ErrorMessage = "Описание неисправности должно содержать минимум 10 символов.")]
    private string _failureDescription = string.Empty;

    [ObservableProperty]
    private DateTime? _eliminationDate;

    [ObservableProperty]
    private RequestStatus _status = RequestStatus.New;

    [ObservableProperty]
    private string? _rejectionReason;

    [ObservableProperty]
    private string? _attachmentPath;

    [ObservableProperty]
    private string? _attachmentFileName;

    [ObservableProperty]
    private string? _notes;

    [ObservableProperty]
    private ObservableCollection<RequestStatus> _statuses = new(Enum.GetValues<RequestStatus>());

    [ObservableProperty]
    private bool _isRejectionReasonVisible;

    [ObservableProperty]
    private string _validationSummary = string.Empty;

    public bool IsEditMode => _isEditMode;
    public string FormTitle => _isEditMode ? "Редактирование заявки" : "Создание заявки";

    public event Action? Saved;
    public event Action? Cancelled;

    public RequestEditViewModel(
        IRequestService requestService,
        IUnitOfWork unitOfWork,
        IAuthService authService,
        IFileService fileService,
        IDialogService dialogService)
    {
        _requestService = requestService;
        _unitOfWork = unitOfWork;
        _authService = authService;
        _fileService = fileService;
        _dialogService = dialogService;
    }

    public async Task LoadAsync(int? requestId)
    {
        try
        {
            IsBusy = true;
            _requestId = requestId ?? 0;
            _isEditMode = requestId.HasValue && requestId.Value > 0;
            OnPropertyChanged(nameof(IsEditMode));
            OnPropertyChanged(nameof(FormTitle));
            Title = FormTitle;

            await LoadReferenceDataAsync();

            if (_isEditMode)
            {
                var request = await _requestService.GetByIdWithDetailsAsync(_requestId);
                if (request == null)
                {
                    _dialogService.ShowError("Заявка не найдена.");
                    Cancelled?.Invoke();
                    return;
                }

                RequestNumber = request.RequestNumber;
                FailureDate = request.FailureDate;
                RegistrationDate = request.RegistrationDate;
                SelectedFarm = Farms.FirstOrDefault(f => f.Id == request.FarmId);
                SelectedCompany = Companies.FirstOrDefault(c => c.Id == request.CompanyId);
                SelectedDetail = Details.FirstOrDefault(d => d.Id == request.DetailASEId);
                SelectedEmployee = Employees.FirstOrDefault(e => e.Id == request.RIOEmployeeId);
                FailureDescription = request.FailureDescription;
                EliminationDate = request.EliminationDate;
                Status = request.Status;
                RejectionReason = request.RejectionReason;
                AttachmentPath = request.AttachmentPath;
                AttachmentFileName = string.IsNullOrWhiteSpace(request.AttachmentPath) ? null : Path.GetFileName(request.AttachmentPath);
                Notes = request.Notes;
            }
            else
            {
                RequestNumber = await _requestService.GenerateRequestNumberAsync();
                RegistrationDate = DateTime.Now;
                FailureDate = DateTime.Today;
                Status = RequestStatus.New;
            }

            UpdateRejectionVisibility();
            ValidateAllProperties();
            ValidationSummary = string.Empty;
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при загрузке формы заявки: {ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadReferenceDataAsync()
    {
        var farms = await _unitOfWork.Farms.GetAllAsync();
        Farms = new ObservableCollection<Farm>(farms.OrderBy(f => f.Name));

        var companies = await _unitOfWork.Companies.GetAllAsync();
        Companies = new ObservableCollection<Company>(companies.OrderBy(c => c.Name));

        var details = await _unitOfWork.DetailsASE.GetAllAsync();
        Details = new ObservableCollection<DetailASE>(details.OrderBy(d => d.Code));

        var employees = await _unitOfWork.RIOEmployees.GetAllAsync();
        Employees = new ObservableCollection<RIOEmployee>(employees.OrderBy(e => e.FullName));
    }

    partial void OnStatusChanged(RequestStatus value)
    {
        UpdateRejectionVisibility();
        ValidateRejectionReason();
    }

    partial void OnRejectionReasonChanged(string? value)
    {
        ValidateRejectionReason();
    }

    partial void OnFailureDateChanged(DateTime? value)
    {
        ValidateAllProperties();
    }

    partial void OnEliminationDateChanged(DateTime? value)
    {
        ValidateAllProperties();
    }

    private void UpdateRejectionVisibility()
    {
        IsRejectionReasonVisible = Status == RequestStatus.Rejected;
    }

    private void ValidateRejectionReason()
    {
        ClearErrors(nameof(RejectionReason));
        if (Status == RequestStatus.Rejected && string.IsNullOrWhiteSpace(RejectionReason))
        {
            // Валидация через DataAnnotation не подходит для условного правила, добавляем вручную
        }
    }

    [RelayCommand]
    private void AttachFile()
    {
        try
        {
            var filePath = _dialogService.ShowOpenFileDialog("Все файлы (*.*)|*.*|Изображения (*.jpg;*.png;*.pdf)|*.jpg;*.jpeg;*.png;*.pdf|Документы (*.docx;*.xlsx)|*.docx;*.xlsx");
            if (string.IsNullOrWhiteSpace(filePath))
                return;

            AttachmentPath = filePath; // временно хранится исходный путь до сохранения
            AttachmentFileName = Path.GetFileName(filePath);
        }
        catch (Exception ex)
        {
            _dialogService.ShowError($"Ошибка при выборе файла: {ex.Message}");
        }
    }

    [RelayCommand]
    private void RemoveAttachment()
    {
        AttachmentPath = null;
        AttachmentFileName = null;
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        try
        {
            ErrorMessage = null;
            ValidationSummary = string.Empty;
            ValidateAllProperties();

            var errors = new List<string>();
            if (SelectedFarm == null) errors.Add("Выберите хозяйство.");
            if (SelectedCompany == null) errors.Add("Выберите компанию.");
            if (SelectedDetail == null) errors.Add("Выберите деталь АСЕ.");
            if (SelectedEmployee == null) errors.Add("Выберите сотрудника РИО.");
            if (!FailureDate.HasValue) errors.Add("Укажите дату неисправности.");
            if (FailureDate.HasValue && FailureDate.Value.Date > DateTime.Today) errors.Add("Дата неисправности не может быть в будущем.");
            if (EliminationDate.HasValue && FailureDate.HasValue && EliminationDate.Value.Date < FailureDate.Value.Date)
                errors.Add("Дата устранения не может быть раньше даты неисправности.");
            if (string.IsNullOrWhiteSpace(FailureDescription) || FailureDescription.Trim().Length < 10)
                errors.Add("Описание неисправности должно содержать минимум 10 символов.");
            if (Status == RequestStatus.Rejected && string.IsNullOrWhiteSpace(RejectionReason))
                errors.Add("При статусе \"Отклонена\" необходимо указать причину отклонения.");

            if (errors.Count > 0 || HasErrors)
            {
                ValidationSummary = string.Join("\n", errors);
                if (string.IsNullOrWhiteSpace(ValidationSummary) && HasErrors)
                    ValidationSummary = string.Join("\n", GetErrors().Select(e => e.ErrorMessage).Where(m => !string.IsNullOrWhiteSpace(m)));
                return;
            }

            IsBusy = true;

            // Обработка вложения
            string? storedAttachmentPath = AttachmentPath;
            if (!string.IsNullOrWhiteSpace(AttachmentPath) && File.Exists(AttachmentPath))
            {
                // Если это новый файл (абсолютный путь на диске, не из хранилища)
                var attachmentsDir = _fileService.GetAttachmentsDirectory();
                if (!AttachmentPath.StartsWith(attachmentsDir, StringComparison.OrdinalIgnoreCase))
                {
                    storedAttachmentPath = await _fileService.SaveAttachmentAsync(AttachmentPath);
                }
            }
            else if (!string.IsNullOrWhiteSpace(AttachmentPath) && !_fileService.AttachmentExists(AttachmentPath))
            {
                // Если путь не существует и это не реальный файл - возможно уже сохранённое имя
                var fullPath = _fileService.GetFullPath(AttachmentPath);
                if (!File.Exists(fullPath))
                    storedAttachmentPath = null;
            }

            var request = new Request
            {
                Id = _requestId,
                RequestNumber = RequestNumber.Trim(),
                FailureDate = FailureDate!.Value.Date,
                RegistrationDate = RegistrationDate,
                FarmId = SelectedFarm!.Id,
                CompanyId = SelectedCompany!.Id,
                DetailASEId = SelectedDetail!.Id,
                RIOEmployeeId = SelectedEmployee!.Id,
                RegisteredById = _authService.CurrentUser?.Id ?? 0,
                FailureDescription = FailureDescription.Trim(),
                EliminationDate = EliminationDate?.Date,
                Status = Status,
                RejectionReason = Status == RequestStatus.Rejected ? RejectionReason?.Trim() : null,
                AttachmentPath = storedAttachmentPath,
                Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim()
            };

            var userName = _authService.CurrentUser?.FullName ?? "Система";

            if (_isEditMode)
            {
                await _requestService.UpdateAsync(request, userName);
                _dialogService.ShowInfo("Заявка успешно обновлена.", "Сохранение");
            }
            else
            {
                await _requestService.CreateAsync(request, userName);
                _dialogService.ShowInfo("Заявка успешно создана.", "Сохранение");
            }

            Saved?.Invoke();
        }
        catch (Exception ex)
        {
            ValidationSummary = ex.Message;
            _dialogService.ShowError($"Ошибка при сохранении заявки:\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void Cancel()
    {
        Cancelled?.Invoke();
    }
}
