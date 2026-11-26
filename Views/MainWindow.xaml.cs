using System.Windows;
using System.Windows.Input;
using GomselmashWarranty.WPF.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace GomselmashWarranty.WPF.Views;

/// <summary>
/// Главное окно приложения.
/// </summary>
public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;
        _viewModel.LogoutRequested += OnLogoutRequested;

        // Горячие клавиши
        CommandBindings.Add(new CommandBinding(ApplicationCommands.New, async (_, _) => await ForwardShortcutAsync(h => h.HandleNewAsync())));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, async (_, _) => await ForwardShortcutAsync(h => h.HandleSaveAsync())));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Find, async (_, _) => await ForwardShortcutAsync(h => h.HandleSearchAsync())));
        CommandBindings.Add(new CommandBinding(ApplicationCommands.Delete, async (_, _) => await ForwardShortcutAsync(h => h.HandleDeleteAsync())));

        InputBindings.Add(new KeyBinding(ApplicationCommands.New, Key.N, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(ApplicationCommands.Save, Key.S, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(ApplicationCommands.Find, Key.F, ModifierKeys.Control));
        InputBindings.Add(new KeyBinding(ApplicationCommands.Delete, Key.Delete, ModifierKeys.None));
    }

    private async Task ForwardShortcutAsync(Func<IKeyboardShortcutHandler, Task> action)
    {
        if (_viewModel.CurrentViewModel is IKeyboardShortcutHandler handler)
        {
            await action(handler);
        }
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        await _viewModel.InitializeAsync();
    }

    private void OnLogoutRequested()
    {
        _viewModel.LogoutRequested -= OnLogoutRequested;
        var loginWindow = App.Services.GetRequiredService<LoginWindow>();
        Hide();
        var result = loginWindow.ShowDialog();
        if (result == true)
        {
            // Пересоздаём главное окно после повторного входа
            var newMainWindow = App.Services.GetRequiredService<MainWindow>();
            Application.Current.MainWindow = newMainWindow;
            newMainWindow.Show();
            Close();
        }
        else
        {
            Application.Current.Shutdown();
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _viewModel.LogoutRequested -= OnLogoutRequested;
        base.OnClosed(e);
    }
}
