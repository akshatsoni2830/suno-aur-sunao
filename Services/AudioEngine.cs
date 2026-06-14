using MultiAudioRouter.Models;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using PlaybackState = MultiAudioRouter.Models.PlaybackState;

namespace MultiAudioRouter.Services;

/// <summary>
/// Core audio routing engine. Captures system audio via WASAPI loopback
/// and routes it simultaneously to multiple output devices.
/// 
/// CRITICAL: The loopback captures from the Windows default render device.
/// If we route audio BACK to that same device, it creates a feedback loop
/// (captured audio → played → re-captured → amplified → bass rumble/vibrations).
/// 
/// Solution: We detect the default device and skip it from routing. The user
/// already hears audio on the default device natively — we only need to route
/// to the ADDITIONAL devices.
/// </summary>
public class AudioEngine : IAudioEngine
{
    private WasapiLoopbackCapture? _loopbackCapture;
    private readonly Dictionary<string, OutputDeviceContext> _outputDevices = new();
    private readonly MMDeviceEnumerator _enumerator = new();
    private readonly object _lock = new();
    private float _masterVolume = 0.7f;
    private PlaybackState _state = PlaybackState.Stopped;
    private WaveFormat? _captureFormat;
    private string? _defaultDeviceId;

    /// <summary>
    /// Holds the output player and its buffer for a single output device.
    /// </summary>
    private class OutputDeviceContext : IDisposable
    {
        public IWavePlayer Output { get; }
        public BufferedWaveProvider Buffer { get; }
        public string DeviceId { get; }

        public OutputDeviceContext(IWavePlayer output, BufferedWaveProvider buffer, string deviceId)
        {
            Output = output;
            Buffer = buffer;
            DeviceId = deviceId;
        }

        public void Dispose()
        {
            try { Output.Stop(); } catch { }
            try { Output.Dispose(); } catch { }
        }
    }

    public PlaybackState State
    {
        get => _state;
        private set
        {
            if (_state != value)
            {
                _state = value;
                StateChanged?.Invoke(this, value);
            }
        }
    }

    public float MasterVolume
    {
        get => _masterVolume;
        set => _masterVolume = Math.Clamp(value, 0f, 1f);
    }

    public event EventHandler<PlaybackState>? StateChanged;
    public event EventHandler<string>? ErrorOccurred;

    /// <summary>
    /// Start routing system audio to all provided devices.
    /// The default render device is automatically excluded from routing
    /// to prevent audio feedback loops.
    /// </summary>
    public void Play(IReadOnlyList<AudioDevice> devices)
    {
        if (State == PlaybackState.Playing) return;

        if (State == PlaybackState.Paused)
        {
            Resume();
            return;
        }

        try
        {
            // Identify the default render device — this is what loopback captures FROM
            try
            {
                var defaultDevice = _enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
                _defaultDeviceId = defaultDevice.ID;
            }
            catch
            {
                ErrorOccurred?.Invoke(this, "No default audio device found. Please set one in Windows Sound Settings.");
                return;
            }

            // Initialize loopback capture on the default render device
            _loopbackCapture = new WasapiLoopbackCapture();
            _captureFormat = _loopbackCapture.WaveFormat;

            // Initialize output for each selected device EXCEPT the default device
            int skippedDefault = 0;
            foreach (var device in devices)
            {
                // SKIP the default device to prevent feedback loop
                if (device.Identifier == _defaultDeviceId)
                {
                    skippedDefault++;
                    continue;
                }

                try
                {
                    InitializeOutputDevice(device);
                }
                catch (Exception ex)
                {
                    ErrorOccurred?.Invoke(this, $"Failed to initialize '{device.FriendlyName}': {ex.Message}");
                }
            }

            if (_outputDevices.Count == 0)
            {
                string msg = skippedDefault > 0
                    ? "The only selected device is the default output (already playing audio). Select an additional device to route to."
                    : "No output devices could be initialized.";
                ErrorOccurred?.Invoke(this, msg);
                _loopbackCapture.Dispose();
                _loopbackCapture = null;
                return;
            }

            // Wire up the data available event
            _loopbackCapture.DataAvailable += OnDataAvailable;
            _loopbackCapture.RecordingStopped += OnRecordingStopped;

            // Start all outputs first so their buffers are ready
            lock (_lock)
            {
                foreach (var ctx in _outputDevices.Values)
                {
                    ctx.Output.Play();
                }
            }

            // Start capturing
            _loopbackCapture.StartRecording();
            State = PlaybackState.Playing;

            if (skippedDefault > 0)
            {
                ErrorOccurred?.Invoke(this,
                    "Note: Default device already plays audio natively — routing to additional devices only.");
            }
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Cannot start routing: {ex.Message}");
            CleanupResources();
        }
    }

    /// <summary>
    /// Pause audio routing without disposing resources.
    /// </summary>
    public void Pause()
    {
        if (State != PlaybackState.Playing) return;

        try
        {
            _loopbackCapture?.StopRecording();

            lock (_lock)
            {
                foreach (var ctx in _outputDevices.Values)
                {
                    try { ctx.Output.Pause(); } catch { }
                }
            }
        }
        catch { }

        State = PlaybackState.Paused;
    }

    /// <summary>
    /// Stop audio routing and dispose all resources.
    /// </summary>
    public void Stop()
    {
        if (State == PlaybackState.Stopped) return;
        CleanupResources();
        State = PlaybackState.Stopped;
    }

    /// <summary>
    /// Add a device to active routing during playback (hot-add).
    /// Will refuse to add the default device (feedback prevention).
    /// </summary>
    public void AddDevice(AudioDevice device)
    {
        if (State != PlaybackState.Playing) return;
        if (_captureFormat == null) return;

        // Prevent feedback loop
        if (device.Identifier == _defaultDeviceId)
        {
            ErrorOccurred?.Invoke(this,
                $"'{device.FriendlyName}' is the default device (already playing). Cannot route to it.");
            return;
        }

        lock (_lock)
        {
            if (_outputDevices.ContainsKey(device.Identifier)) return;

            try
            {
                InitializeOutputDevice(device);
                _outputDevices[device.Identifier].Output.Play();
            }
            catch (Exception ex)
            {
                ErrorOccurred?.Invoke(this, $"Failed to add '{device.FriendlyName}': {ex.Message}");
            }
        }
    }

    /// <summary>
    /// Remove a device from active routing during playback (hot-remove).
    /// </summary>
    public void RemoveDevice(string deviceId)
    {
        lock (_lock)
        {
            if (_outputDevices.TryGetValue(deviceId, out var ctx))
            {
                ctx.Dispose();
                _outputDevices.Remove(deviceId);
            }
        }
    }

    /// <summary>
    /// Handles incoming audio data from loopback capture.
    /// Applies master volume and feeds each output device's buffer.
    /// </summary>
    private void OnDataAvailable(object? sender, WaveInEventArgs e)
    {
        if (e.BytesRecorded == 0) return;

        // Copy the buffer so we don't modify the capture buffer
        byte[] buffer = new byte[e.BytesRecorded];
        Array.Copy(e.Buffer, buffer, e.BytesRecorded);

        // Apply master volume — WASAPI loopback delivers IEEE float (4 bytes per sample)
        float volume = _masterVolume;
        if (Math.Abs(volume - 1.0f) > 0.001f)
        {
            int sampleCount = buffer.Length / 4;
            for (int i = 0; i < sampleCount; i++)
            {
                int offset = i * 4;
                float sample = BitConverter.ToSingle(buffer, offset);
                sample *= volume;
                BitConverter.TryWriteBytes(buffer.AsSpan(offset, 4), sample);
            }
        }

        // Feed the buffer to all output devices
        lock (_lock)
        {
            var devicesToRemove = new List<string>();

            foreach (var kvp in _outputDevices)
            {
                try
                {
                    kvp.Value.Buffer.AddSamples(buffer, 0, buffer.Length);
                }
                catch
                {
                    devicesToRemove.Add(kvp.Key);
                }
            }

            foreach (var id in devicesToRemove)
            {
                try { _outputDevices[id].Dispose(); } catch { }
                _outputDevices.Remove(id);
                ErrorOccurred?.Invoke(this, "A device was removed due to an error.");
            }
        }
    }

    private void OnRecordingStopped(object? sender, StoppedEventArgs e)
    {
        if (e.Exception != null)
        {
            ErrorOccurred?.Invoke(this, $"Recording stopped: {e.Exception.Message}");
        }
    }

    private void Resume()
    {
        try
        {
            lock (_lock)
            {
                foreach (var ctx in _outputDevices.Values)
                {
                    ctx.Buffer.ClearBuffer();
                    try { ctx.Output.Play(); } catch { }
                }
            }

            _loopbackCapture?.StartRecording();
            State = PlaybackState.Playing;
        }
        catch (Exception ex)
        {
            ErrorOccurred?.Invoke(this, $"Cannot resume: {ex.Message}");
        }
    }

    /// <summary>
    /// Creates an output player + BufferedWaveProvider for the given device.
    /// Uses WasapiOut with shared mode, event-driven, and generous latency.
    /// </summary>
    private void InitializeOutputDevice(AudioDevice device)
    {
        if (_captureFormat == null)
            throw new InvalidOperationException("Capture format not initialized.");

        var mmDevice = _enumerator.GetDevice(device.Identifier);

        // Shared mode, event-driven, 300ms latency for stability
        var wasapiOut = new WasapiOut(mmDevice, AudioClientShareMode.Shared, true, 300);

        var waveProvider = new BufferedWaveProvider(_captureFormat)
        {
            // 5 seconds of buffer capacity
            BufferLength = _captureFormat.AverageBytesPerSecond * 5,
            DiscardOnBufferOverflow = true
        };

        wasapiOut.Init(waveProvider);

        var context = new OutputDeviceContext(wasapiOut, waveProvider, device.Identifier);
        _outputDevices[device.Identifier] = context;
    }

    private void CleanupResources()
    {
        if (_loopbackCapture != null)
        {
            try
            {
                _loopbackCapture.DataAvailable -= OnDataAvailable;
                _loopbackCapture.RecordingStopped -= OnRecordingStopped;
                _loopbackCapture.StopRecording();
                _loopbackCapture.Dispose();
            }
            catch { }
            _loopbackCapture = null;
            _captureFormat = null;
        }

        lock (_lock)
        {
            foreach (var ctx in _outputDevices.Values)
            {
                ctx.Dispose();
            }
            _outputDevices.Clear();
        }

        _defaultDeviceId = null;
    }

    public void Dispose()
    {
        CleanupResources();
        _enumerator.Dispose();
    }
}
