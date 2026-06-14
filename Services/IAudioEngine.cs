using MultiAudioRouter.Models;

namespace MultiAudioRouter.Services;

/// <summary>
/// Core audio routing engine that captures system audio and routes to multiple devices.
/// </summary>
public interface IAudioEngine : IDisposable
{
    /// <summary>
    /// Current playback state of the engine.
    /// </summary>
    PlaybackState State { get; }

    /// <summary>
    /// Current master volume (0.0 to 1.0).
    /// </summary>
    float MasterVolume { get; set; }

    /// <summary>
    /// Raised when the playback state changes.
    /// </summary>
    event EventHandler<PlaybackState>? StateChanged;

    /// <summary>
    /// Raised when an error occurs during audio operations.
    /// </summary>
    event EventHandler<string>? ErrorOccurred;

    /// <summary>
    /// Start routing audio to all registered devices.
    /// </summary>
    void Play(IReadOnlyList<AudioDevice> devices);

    /// <summary>
    /// Pause audio routing without disposing resources.
    /// </summary>
    void Pause();

    /// <summary>
    /// Stop audio routing and dispose all resources.
    /// </summary>
    void Stop();

    /// <summary>
    /// Add a device to active routing (hot-add during playback).
    /// </summary>
    void AddDevice(AudioDevice device);

    /// <summary>
    /// Remove a device from active routing (hot-remove during playback).
    /// </summary>
    void RemoveDevice(string deviceId);
}
