using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using GomselmashWarranty.Domain.Enums;

namespace GomselmashWarranty.WPF.Converters;

public class StatusToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RequestStatus status)
        {
            return status switch
            {
                RequestStatus.New => new SolidColorBrush(Color.FromRgb(33, 150, 243)),       // Синий
                RequestStatus.InWork => new SolidColorBrush(Color.FromRgb(255, 152, 0)),     // Оранжевый
                RequestStatus.Approved => new SolidColorBrush(Color.FromRgb(76, 175, 80)),   // Зелёный
                RequestStatus.Rejected => new SolidColorBrush(Color.FromRgb(244, 67, 54)),   // Красный
                RequestStatus.Completed => new SolidColorBrush(Color.FromRgb(158, 158, 158)),// Серый
                _ => new SolidColorBrush(Colors.Gray)
            };
        }

        return new SolidColorBrush(Colors.Gray);
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
