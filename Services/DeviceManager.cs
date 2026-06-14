using MultiAudioRouter.Models;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace MultiAudioRouter.Services;

/// <summary>
/// Manages audio device discovery, tracking, and selection using WASAPI.
/// </summary>
public class DeviceManager : IDeviceManager
{
    private readonly List<AudioDevice> _availableDevices = new();
    private readonly MMDeviceEnumerator _enumerator;
    private readonly NotificationClient _notificationClient;
    private bool _disposed;

    public IReadOnlyList<AudioDevice> AvailableDevices => _availableDevices.AsReadOnly();

    public IReadOnlyList<AudioDevice> SelectedDevices =>
        _availableDevices.Where(d => d.IsSelected && d.IsConnected).ToList().AsReadOnly();

    public event EventHandler? DevicesChanged;

    public DeviceManager()
    {
        _enumerator = new MMDeviceEnumerator();
        _notificationClient = new NotificationClient(this);
        _enumerator.RegisterEndpointNotificationCallback(_notificationClient);
        RefreshDevices();
    }

    /// <summary>
    /// Re-enumerates all active audio output devices from Windows.
    /// </summary>
    public void RefreshDevices()
    {
        var currentSelections = _availableDevices
            .Where(d => d.IsSelected)
            .Select(d => d.Identifier)
            .ToHashSet();

        _availableDevices.Clear();

        try
        {
            var devices = _enumerator.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active);

            // Get the default device to place it first
            string? defaultDeviceId = null;
            try
            {
                var defaultDevice = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                defaultDeviceId = defaultDevice.ID;
            }
            catch
            {
                // No default device set — that's fine
            }

            foreach (var device in devices)
            {
                var audioDevice = new AudioDevice
                {
                    Identifier = device.ID,
                    FriendlyName = device.FriendlyName,
                    DeviceType = InferDeviceType(device.FriendlyName),
                    IsConnected = true,
                    IsSelected = currentSelections.Contains(device.ID)
                };
                _availableDevices.Add(audioDevice);
            }

            // Sort: default device first, then alphabetically
            _availableDevices.Sort((a, b) =>
            {
                if (a.Identifier == defaultDeviceId) return -1;
                if (b.Identifier == defaultDeviceId) return 1;
                return string.Compare(a.FriendlyName, b.FriendlyName, StringComparison.OrdinalIgnoreCase);
            });
        }
        catch (Exception)
        {
            // Device enumeration failed — leave list empty
        }

        DevicesChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SelectDevice(string deviceId)
    {
        var device = _availableDevices.FirstOrDefault(d => d.Identifier == deviceId);
        if (device != null && device.IsConnected)
        {
            device.IsSelected = true;
        }
    }

    public void DeselectDevice(string deviceId)
    {
        var device = _availableDevices.FirstOrDefault(d => d.Identifier == deviceId);
        if (device != null)
        {
            device.IsSelected = false;
        }
    }

    /// <summary>
    /// Infers device connection type from the device's friendly name.
    /// </summary>
    private static DeviceType InferDeviceType(string friendlyName)
    {
        var name = friendlyName.ToLowerInvariant();

        if (name.Contains("bluetooth") || name.Contains("wireless") || name.Contains(" bt "))
            return DeviceType.Bluetooth;

        if (name.Contains("hdmi") || name.Contains("displayport") || name.Contains("dp audio"))
            return DeviceType.HDMI;

        if (name.Contains("usb"))
            return DeviceType.USB;

        if (name.Contains("digital") || name.Contains("optical") || name.Contains("spdif") || name.Contains("s/pdif"))
            return DeviceType.Digital;

        return DeviceType.Wired;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _enumerator.UnregisterEndpointNotificationCallback(_notificationClient);
        _enumerator.Dispose();
    }

    /// <summary>
    /// Handles Windows audio device change notifications.
    /// </summary>
    private class NotificationClient : IMMNotificationClient
    {
        private readonly DeviceManager _manager;

        public NotificationClient(DeviceManager manager)
        {
            _manager = manager;
        }

        public void OnDeviceStateChanged(string deviceId, DeviceState newState)
        {
            _manager.RefreshDevices();
        }

        public void OnDeviceAdded(string pwstrDeviceId)
        {
            _manager.RefreshDevices();
        }

        public void OnDeviceRemoved(string deviceId)
        {
            _manager.RefreshDevices();
        }

        public void OnDefaultDeviceChanged(DataFlow flow, Role role, string defaultDeviceId)
        {
            // We only care about render (output) devices
            if (flow == DataFlow.Render)
            {
                _manager.RefreshDevices();
            }
        }

        public void OnPropertyValueChanged(string pwstrDeviceId, PropertyKey key)
        {
            // Not needed for our use case
        }
    }
}
