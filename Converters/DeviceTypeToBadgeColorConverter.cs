using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using MultiAudioRouter.Models;

namespace MultiAudioRouter.Converters;

/// <summary>
/// Converts DeviceType to a subtle badge background color.
/// </summary>
public class DeviceTypeToBadgeColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var color = value is DeviceType type ? type switch
        {
            DeviceType.Bluetooth => "#5E81AC",  // Blue
            DeviceType.USB => "#A3BE8C",        // Green
            DeviceType.HDMI => "#EBCB8B",       // Yellow
            DeviceType.Digital => "#B48EAD",    // Purple
            _ => "#4C566A"                      // Gray
        } : "#4C566A";

        return new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
