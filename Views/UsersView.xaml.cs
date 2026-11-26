using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using GomselmashWarranty.WPF.ViewModels;

namespace GomselmashWarranty.WPF.Views;

public partial class UsersView : UserControl
{
    public UsersView()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
    }

    private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.OldValue is INotifyPropertyChanged oldNpc)
            oldNpc.PropertyChanged -= VmOnPropertyChanged;
        if (e.NewValue is INotifyPropertyChanged newNpc)
            newNpc.PropertyChanged += VmOnPropertyChanged;
    }

    private void VmOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        // При открытии формы очищаем PasswordBox (пароль не показывается)
        if (e.PropertyName == nameof(UsersViewModel.IsFormOpen) && DataContext is UsersViewModel vm && vm.IsFormOpen)
        {
            Dispatcher.Invoke(() => UserPasswordBox.Password = string.Empty);
        }
    }

    private void UserPasswordBox_OnPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is UsersViewModel vm && sender is PasswordBox pb)
        {
            vm.Password = pb.Password;
        }
    }
}
