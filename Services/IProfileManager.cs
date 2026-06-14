using MultiAudioRouter.Models;

namespace MultiAudioRouter.Services;

/// <summary>
/// Handles saving, loading, and deleting device profiles.
/// </summary>
public interface IProfileManager
{
    /// <summary>
    /// All saved profiles.
    /// </summary>
    IReadOnlyList<AudioProfile> Profiles { get; }

    /// <summary>
    /// Save a new profile or overwrite an existing one.
    /// </summary>
    void SaveProfile(string name, List<string> deviceIds);

    /// <summary>
    /// Load a profile by name.
    /// </summary>
    AudioProfile? LoadProfile(string name);

    /// <summary>
    /// Delete a profile by name.
    /// </summary>
    void DeleteProfile(string name);

    /// <summary>
    /// Refresh the profile list from disk.
    /// </summary>
    void RefreshProfiles();
}
