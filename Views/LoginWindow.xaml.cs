using System.Windows;
using System.Windows.Controls;
using GomselmashWarranty.WPF.ViewModels;

namespace GomselmashWarranty.WPF.Views;

/// <summary>
/// Окно авторизации.
/// </summary>
public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.LoginCompleted += OnLoginCompleted;
    }

    private void OnLoginCompleted()
    {
        DialogResult = true;
        Close();
    }

    private void PasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is PasswordBox passwordBox)
        {
            _viewModel.Password = passwordBox.Password;
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.LoginCompleted -= OnLoginCompleted;
        base.OnClosed(e);
    }
}
