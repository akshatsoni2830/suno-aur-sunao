namespace MultiAudioRouter.Models;

/// <summary>
/// Persists the user's last-used preferences between sessions.
/// </summary>
public class AppSettings
{
    /// <summary>
    /// The volume level the user had set when the application was last closed (0-100).
    /// </summary>
    public int LastMasterVolume { get; set; } = 70;

    /// <summary>
    /// The name of the profile the user last loaded, if any.
    /// </summary>
    public string? LastSelectedProfileName { get; set; }

    /// <summary>
    /// The last window width.
    /// </summary>
    public double WindowWidth { get; set; } = 900;

    /// <summary>
    /// The last window height.
    /// </summary>
    public double WindowHeight { get; set; } = 600;

    /// <summary>
    /// The last window X position.
    /// </summary>
    public double WindowLeft { get; set; } = 100;

    /// <summary>
    /// The last window Y position.
    /// </summary>
    public double WindowTop { get; set; } = 100;

    /// <summary>
    /// The list of device IDs that were last selected.
    /// </summary>
    public List<string> LastSelectedDeviceIds { get; set; } = new();
}
