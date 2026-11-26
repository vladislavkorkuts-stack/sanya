using System.Globalization;
using System.Windows.Data;
using GomselmashWarranty.Domain.Enums;

namespace GomselmashWarranty.WPF.Converters;

public class StatusToDisplayNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is RequestStatus status)
            return status.ToDisplayName();
        return null!;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string s)
            return EnumExtensions.ParseRequestStatus(s);
        return RequestStatus.New;
    }
}
