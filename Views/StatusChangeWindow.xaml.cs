using System.Windows;
using System.Windows.Controls;
using GomselmashWarranty.Domain.Enums;

namespace GomselmashWarranty.WPF.Views;

public partial class StatusChangeWindow : Window
{
    public RequestStatus SelectedStatus { get; private set; }
    public string? Comment { get; private set; }

    private readonly RequestStatus _currentStatus;

    public StatusChangeWindow(RequestStatus currentStatus)
    {
        InitializeComponent();
        _currentStatus = currentStatus;

        var statuses = Enum.GetValues<RequestStatus>().ToList();
        StatusComboBox.ItemsSource = statuses.Select(s => s.ToDisplayName()).ToList();
        StatusComboBox.SelectedItem = currentStatus.ToDisplayName();
    }

    private void StatusComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ErrorText.Text = string.Empty;
    }

    private void Apply_Click(object sender, RoutedEventArgs e)
    {
        if (StatusComboBox.SelectedItem is not string selectedName)
        {
            ErrorText.Text = "Выберите статус.";
            return;
        }

        var newStatus = EnumExtensions.ParseRequestStatus(selectedName);
        var comment = CommentTextBox.Text?.Trim();

        if (newStatus == RequestStatus.Rejected && string.IsNullOrWhiteSpace(comment))
        {
            ErrorText.Text = "При отклонении заявки необходимо указать причину.";
            return;
        }

        if (newStatus == _currentStatus)
        {
            ErrorText.Text = "Выбранный статус совпадает с текущим.";
            return;
        }

        SelectedStatus = newStatus;
        Comment = comment;
        DialogResult = true;
        Close();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
