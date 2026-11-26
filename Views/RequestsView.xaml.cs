using System.Windows.Controls;
using System.Windows.Input;
using GomselmashWarranty.WPF.ViewModels;

namespace GomselmashWarranty.WPF.Views;

public partial class RequestsView : UserControl
{
    public RequestsView()
    {
        InitializeComponent();
    }

    private async void DataGrid_MouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (DataContext is RequestsViewModel vm && vm.SelectedRequest != null)
        {
            await vm.OpenRequestCommand.ExecuteAsync(vm.SelectedRequest);
        }
    }
}
