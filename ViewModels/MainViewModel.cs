using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using MultiAudioRouter.Commands;
using MultiAudioRouter.Models;
using MultiAudioRouter.Services;

namespace MultiAudioRouter.ViewModels;

/// <summary>
/// Main ViewModel that orchestrates all services and exposes state to the UI via data binding.
/// </summary>
public class MainViewModel : INotifyPropertyChanged
{
    private readonly IAudioEngine _audioEngine;
    private readonly IDeviceManager _deviceManager;
    private readonly IProfileManager _profileManager;
    private readonly ISettingsService _settingsService;

    private int _masterVolume = 70;
    private string _statusText = "Stopped";
    private string _profileName = string.Empty;
    private AudioProfile? _selectedProfile;
    private string _statusColor = "#9099A3";

    public MainViewModel(IAudioEngine audioEngine, IDeviceManager deviceManager,
        IProfileManager profileManager, ISettingsService settingsService)
    {
        _audioEngine = audioEngine;
        _deviceManager = deviceManager;
        _profileManager = profileManager;
        _settingsService = settingsService;

        // Initialize commands
        PlayCommand = new RelayCommand(ExecutePlay, () => CanPlay);
        PauseCommand = new RelayCommand(ExecutePause, () => CanPause);
        StopCommand = new RelayCommand(ExecuteStop, () => CanStop);
        RefreshDevicesCommand = new RelayCommand(ExecuteRefreshDevices);
        SaveProfileCommand = new RelayCommand(ExecuteSaveProfile, () => CanSaveProfile);
        LoadProfileCommand = new RelayCommand(ExecuteLoadProfile, () => SelectedProfile != null);
        DeleteProfileCommand = new RelayCommand(ExecuteDeleteProfile, () => SelectedProfile != null);

        // Subscribe to service events
        _audioEngine.StateChanged += OnPlaybackStateChanged;
        _audioEngine.ErrorOccurred += OnAudioError;
        _deviceManager.DevicesChanged += OnDevicesChanged;

        // Load initial state
        LoadDevices();
        LoadProfiles();
        RestoreSettings();
    }

    // --- Observable Collections ---

    public ObservableCollection<AudioDevice> AvailableDevices { get; } = new();
    public ObservableCollection<AudioProfile> Profiles { get; } = new();

    // --- Properties ---

    public int MasterVolume
    {
        get => _masterVolume;
        set
        {
            if (SetField(ref _masterVolume, Math.Clamp(value, 0, 100)))
            {
                _audioEngine.MasterVolume = value / 100f;
            }
        }
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public string StatusColor
    {
        get => _statusColor;
        set => SetField(ref _statusColor, value);
    }

    public string ProfileName
    {
        get => _profileName;
        set
        {
            SetField(ref _profileName, value);
            RelayCommand.RaiseCanExecuteChanged();
        }
    }

    public AudioProfile? SelectedProfile
    {
        get => _selectedProfile;
        set
        {
            SetField(ref _selectedProfile, value);
            RelayCommand.RaiseCanExecuteChanged();
        }
    }

    public PlaybackState CurrentState => _audioEngine.State;

    public int SelectedDeviceCount => AvailableDevices.Count(d => d.IsSelected);

    // --- Command Availability ---

    private bool CanPlay => AvailableDevices.Any(d => d.IsSelected && d.IsConnected)
                            && _audioEngine.State != PlaybackState.Playing;

    private bool CanPause => _audioEngine.State == PlaybackState.Playing;

    private bool CanStop => _audioEngine.State != PlaybackState.Stopped;

    private bool CanSaveProfile => !string.IsNullOrWhiteSpace(ProfileName)
                                   && AvailableDevices.Any(d => d.IsSelected);

    // --- Commands ---

    public ICommand PlayCommand { get; }
    public ICommand PauseCommand { get; }
    public ICommand StopCommand { get; }
    public ICommand RefreshDevicesCommand { get; }
    public ICommand SaveProfileCommand { get; }
    public ICommand LoadProfileCommand { get; }
    public ICommand DeleteProfileCommand { get; }

    // --- Command Implementations ---

    private void ExecutePlay()
    {
        var selectedDevices = AvailableDevices
            .Where(d => d.IsSelected && d.IsConnected)
            .ToList();

        if (selectedDevices.Count == 0)
        {
            StatusText = "No devices selected";
            StatusColor = "#EBCB8B"; // Warning amber
            return;
        }

        _audioEngine.Play(selectedDevices);
    }

    private void ExecutePause()
    {
        _audioEngine.Pause();
    }

    private void ExecuteStop()
    {
        _audioEngine.Stop();
    }

    private void ExecuteRefreshDevices()
    {
        _deviceManager.RefreshDevices();
    }

    private void ExecuteSaveProfile()
    {
        var selectedIds = AvailableDevices
            .Where(d => d.IsSelected)
            .Select(d => d.Identifier)
            .ToList();

        _profileManager.SaveProfile(ProfileName, selectedIds);
        ProfileName = string.Empty;
        LoadProfiles();
        StatusText = "Profile saved";
        StatusColor = "#A3BE8C"; // Green
    }

    private void ExecuteLoadProfile()
    {
        if (SelectedProfile == null) return;

        var profile = _profileManager.LoadProfile(SelectedProfile.Name);
        if (profile == null) return;

        // Deselect all first
        foreach (var device in AvailableDevices)
        {
            device.IsSelected = false;
        }

        // Select devices from profile
        int matched = 0;
        int missing = 0;
        foreach (var id in profile.DeviceIds)
        {
            var device = AvailableDevices.FirstOrDefault(d => d.Identifier == id);
            if (device != null && device.IsConnected)
            {
                device.IsSelected = true;
                matched++;
            }
            else
            {
                missing++;
            }
        }

        OnPropertyChanged(nameof(SelectedDeviceCount));
        RelayCommand.RaiseCanExecuteChanged();

        if (missing > 0)
        {
            StatusText = $"'{profile.Name}' loaded — {missing} device(s) not currently connected";
            StatusColor = "#EBCB8B"; // Warning
        }
        else
        {
            StatusText = $"'{profile.Name}' loaded — {matched} device(s) selected";
            StatusColor = "#A3BE8C"; // Green
        }
    }

    private void ExecuteDeleteProfile()
    {
        if (SelectedProfile == null) return;
        _profileManager.DeleteProfile(SelectedProfile.Name);
        SelectedProfile = null;
        LoadProfiles();
        StatusText = "Profile deleted";
        StatusColor = "#9099A3"; // Muted
    }

    // --- Event Handlers ---

    private void OnPlaybackStateChanged(object? sender, PlaybackState state)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            switch (state)
            {
                case PlaybackState.Playing:
                    StatusText = $"Routing Active — {SelectedDeviceCount} device(s)";
                    StatusColor = "#A3BE8C"; // Green
                    break;
                case PlaybackState.Paused:
                    StatusText = "Paused";
                    StatusColor = "#EBCB8B"; // Amber
                    break;
                case PlaybackState.Stopped:
                    StatusText = "Stopped";
                    StatusColor = "#9099A3"; // Gray
                    break;
            }
            OnPropertyChanged(nameof(CurrentState));
            RelayCommand.RaiseCanExecuteChanged();
        });
    }

    private void OnAudioError(object? sender, string message)
    {
        Application.Current?.Dispatcher.Invoke(() =>
        {
            StatusText = message;
            StatusColor = "#BF616A"; // Red
        });
    }

    private void OnDevicesChanged(object? sender, EventArgs e)
    {
        Application.Current?.Dispatcher.Invoke(LoadDevices);
    }

    // --- Helpers ---

    private void LoadDevices()
    {
        var selectedIds = AvailableDevices
            .Where(d => d.IsSelected)
            .Select(d => d.Identifier)
            .ToHashSet();

        AvailableDevices.Clear();
        foreach (var device in _deviceManager.AvailableDevices)
        {
            if (selectedIds.Contains(device.Identifier))
                device.IsSelected = true;

            // Subscribe to selection changes for dynamic routing
            device.PropertyChanged += OnDevicePropertyChanged;
            AvailableDevices.Add(device);
        }

        OnPropertyChanged(nameof(SelectedDeviceCount));
        RelayCommand.RaiseCanExecuteChanged();
    }

    private void OnDevicePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(AudioDevice.IsSelected) && sender is AudioDevice device)
        {
            OnPropertyChanged(nameof(SelectedDeviceCount));
            RelayCommand.RaiseCanExecuteChanged();

            // Hot-add/remove during playback
            if (_audioEngine.State == PlaybackState.Playing)
            {
                if (device.IsSelected && device.IsConnected)
                {
                    _audioEngine.AddDevice(device);
                }
                else
                {
                    _audioEngine.RemoveDevice(device.Identifier);
                }
                StatusText = $"Routing Active — {SelectedDeviceCount} device(s)";
            }
        }
    }

    private void LoadProfiles()
    {
        Profiles.Clear();
        foreach (var profile in _profileManager.Profiles)
        {
            Profiles.Add(profile);
        }
    }

    private void RestoreSettings()
    {
        var settings = _settingsService.Load();
        MasterVolume = settings.LastMasterVolume;

        // Restore device selections
        foreach (var id in settings.LastSelectedDeviceIds)
        {
            var device = AvailableDevices.FirstOrDefault(d => d.Identifier == id);
            if (device != null && device.IsConnected)
            {
                device.IsSelected = true;
            }
        }

        OnPropertyChanged(nameof(SelectedDeviceCount));
        RelayCommand.RaiseCanExecuteChanged();
    }

    /// <summary>
    /// Save current state to settings. Called when the application is closing.
    /// </summary>
    public void SaveSettings(double windowWidth, double windowHeight, double windowLeft, double windowTop)
    {
        var settings = new AppSettings
        {
            LastMasterVolume = MasterVolume,
            LastSelectedDeviceIds = AvailableDevices
                .Where(d => d.IsSelected)
                .Select(d => d.Identifier)
                .ToList(),
            LastSelectedProfileName = SelectedProfile?.Name,
            WindowWidth = windowWidth,
            WindowHeight = windowHeight,
            WindowLeft = windowLeft,
            WindowTop = windowTop
        };
        _settingsService.Save(settings);
    }

    /// <summary>
    /// Clean up resources when the application exits.
    /// </summary>
    public void Shutdown()
    {
        _audioEngine.Stop();
        _audioEngine.Dispose();
        _deviceManager.Dispose();
    }

    // --- INotifyPropertyChanged ---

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
