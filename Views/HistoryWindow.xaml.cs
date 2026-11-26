using System.Windows;
using GomselmashWarranty.Domain.Entities;

namespace GomselmashWarranty.WPF.Views;

public partial class HistoryWindow : Window
{
    public HistoryWindow(string requestNumber, IEnumerable<RequestHistory> history)
    {
        InitializeComponent();
        TitleText.Text = $"История изменений заявки {requestNumber}";
        HistoryGrid.ItemsSource = history.OrderByDescending(h => h.ChangedAt).ToList();
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
