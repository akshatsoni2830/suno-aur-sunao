using System.Globalization;
using System.Windows.Data;
using MultiAudioRouter.Models;

namespace MultiAudioRouter.Converters;

/// <summary>
/// Converts a DeviceType enum to a display-friendly string for badges.
/// </summary>
public class DeviceTypeToStringConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is DeviceType type ? type switch
        {
            DeviceType.Wired => "Wired",
            DeviceType.Bluetooth => "Bluetooth",
            DeviceType.USB => "USB",
            DeviceType.HDMI => "HDMI",
            DeviceType.Digital => "Digital",
            _ => "Unknown"
        } : "Unknown";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}
