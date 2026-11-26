using System.Windows;

namespace GomselmashWarranty.WPF.Services;

/// <summary>
/// Сервис отображения диалоговых окон и уведомлений.
/// </summary>
public interface IDialogService
{
    void ShowInfo(string message, string title = "Информация");
    void ShowError(string message, string title = "Ошибка");
    bool Confirm(string message, string title = "Подтверждение");
    string? ShowSaveFileDialog(string filter, string defaultFileName);
    string? ShowOpenFileDialog(string filter);
    string? ShowFolderBrowserDialog(string description = "Выберите папку");
}

public class DialogService : IDialogService
{
    public void ShowInfo(string message, string title = "Информация")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowError(string message, string title = "Ошибка")
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool Confirm(string message, string title = "Подтверждение")
    {
        var result = MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question);
        return result == MessageBoxResult.Yes;
    }

    public string? ShowSaveFileDialog(string filter, string defaultFileName)
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Filter = filter,
            FileName = defaultFileName,
            AddExtension = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowOpenFileDialog(string filter)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Filter = filter,
            CheckFileExists = true
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    public string? ShowFolderBrowserDialog(string description = "Выберите папку")
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = description
        };
        return dialog.ShowDialog() == true ? dialog.FolderName : null;
    }
}
