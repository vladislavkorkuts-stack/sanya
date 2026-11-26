using System.Globalization;
using System.Windows.Data;
using GomselmashWarranty.Domain.Enums;

namespace GomselmashWarranty.WPF.Converters;

public class RoleToDisplayNameConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is UserRole role)
            return role.ToDisplayName();
        return value?.ToString() ?? string.Empty;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
