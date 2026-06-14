using MultiAudioRouter.Models;

namespace MultiAudioRouter.Services;

/// <summary>
/// Handles persistence of application settings between sessions.
/// </summary>
public interface ISettingsService
{
    /// <summary>
    /// Load application settings from disk.
    /// </summary>
    AppSettings Load();

    /// <summary>
    /// Save application settings to disk.
    /// </summary>
    void Save(AppSettings settings);
}
