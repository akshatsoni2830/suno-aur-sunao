using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace MultiAudioRouter.Models;

/// <summary>
/// Represents a single audio output endpoint as discovered by the system.
/// </summary>
public class AudioDevice : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isConnected;

    /// <summary>
    /// The unique Windows device identifier string. Stable across reboots.
    /// </summary>
    public string Identifier { get; set; } = string.Empty;

    /// <summary>
    /// The human-readable name of the device as Windows provides it.
    /// </summary>
    public string FriendlyName { get; set; } = string.Empty;

    /// <summary>
    /// An inferred classification of the device connection type.
    /// </summary>
    public DeviceType DeviceType { get; set; } = DeviceType.Unknown;

    /// <summary>
    /// Whether the device is currently available and active in Windows.
    /// </summary>
    public bool IsConnected
    {
        get => _isConnected;
        set => SetField(ref _isConnected, value);
    }

    /// <summary>
    /// Whether the user has selected this device for audio routing.
    /// </summary>
    public bool IsSelected
    {
        get => _isSelected;
        set => SetField(ref _isSelected, value);
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }

    protected bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return false;
        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }
}
