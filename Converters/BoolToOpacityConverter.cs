using System.Globalization;
using System.Windows.Data;

namespace MultiAudioRouter.Converters;

/// <summary>
/// Converts a boolean (IsConnected) to opacity: true = 1.0, false = 0.5.
/// Used to dim disconnected devices in the device list.
/// </summary>
public class BoolToOpacityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is true ? 1.0 : 0.5;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
