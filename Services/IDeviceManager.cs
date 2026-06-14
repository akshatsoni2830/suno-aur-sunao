using MultiAudioRouter.Models;

namespace MultiAudioRouter.Services;

/// <summary>
/// Handles audio device discovery, tracking, and selection state.
/// </summary>
public interface IDeviceManager : IDisposable
{
    /// <summary>
    /// All currently discovered audio output devices.
    /// </summary>
    IReadOnlyList<AudioDevice> AvailableDevices { get; }

    /// <summary>
    /// Devices currently selected by the user for routing.
    /// </summary>
    IReadOnlyList<AudioDevice> SelectedDevices { get; }

    /// <summary>
    /// Raised when the device list changes (device connected/disconnected).
    /// </summary>
    event EventHandler? DevicesChanged;

    /// <summary>
    /// Refresh the list of available audio devices.
    /// </summary>
    void RefreshDevices();

    /// <summary>
    /// Select a device for audio routing.
    /// </summary>
    void SelectDevice(string deviceId);

    /// <summary>
    /// Deselect a device from audio routing.
    /// </summary>
    void DeselectDevice(string deviceId);
}
