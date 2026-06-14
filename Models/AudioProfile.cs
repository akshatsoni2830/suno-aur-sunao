namespace MultiAudioRouter.Models;

/// <summary>
/// Represents a saved device combination that the user can quickly load.
/// </summary>
public class AudioProfile
{
    /// <summary>
    /// The user-defined name for the profile. Maximum 64 characters.
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// The timestamp when the profile was first saved.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.Now;

    /// <summary>
    /// The list of device identifier strings for all devices in this profile.
    /// </summary>
    public List<string> DeviceIds { get; set; } = new();
}
