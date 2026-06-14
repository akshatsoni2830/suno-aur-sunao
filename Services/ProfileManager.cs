using System.IO;
using System.Text.Json;
using MultiAudioRouter.Models;

namespace MultiAudioRouter.Services;

/// <summary>
/// Handles saving, loading, and deleting device profiles as JSON files.
/// Profiles are stored in %AppData%\MultiAudioRouter\Profiles\.
/// </summary>
public class ProfileManager : IProfileManager
{
    private readonly string _profileDirectory;
    private readonly List<AudioProfile> _profiles = new();
    private static readonly JsonSerializerOptions _jsonOptions = new()
    {
        WriteIndented = true
    };

    public IReadOnlyList<AudioProfile> Profiles => _profiles.AsReadOnly();

    public ProfileManager()
    {
        var appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        _profileDirectory = Path.Combine(appData, "MultiAudioRouter", "Profiles");
        Directory.CreateDirectory(_profileDirectory);
        RefreshProfiles();
    }

    /// <summary>
    /// Save a new profile or overwrite an existing one with the given device IDs.
    /// </summary>
    public void SaveProfile(string name, List<string> deviceIds)
    {
        if (string.IsNullOrWhiteSpace(name)) return;

        name = SanitizeName(name);
        if (name.Length > 64) name = name[..64];

        var profile = new AudioProfile
        {
            Name = name,
            CreatedAt = DateTime.Now,
            DeviceIds = deviceIds
        };

        var filePath = GetFilePath(name);
        var json = JsonSerializer.Serialize(profile, _jsonOptions);
        File.WriteAllText(filePath, json);

        RefreshProfiles();
    }

    /// <summary>
    /// Load a profile by name from disk.
    /// </summary>
    public AudioProfile? LoadProfile(string name)
    {
        var filePath = GetFilePath(name);
        if (!File.Exists(filePath)) return null;

        try
        {
            var json = File.ReadAllText(filePath);
            return JsonSerializer.Deserialize<AudioProfile>(json);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Delete a profile's file from disk.
    /// </summary>
    public void DeleteProfile(string name)
    {
        var filePath = GetFilePath(name);
        if (File.Exists(filePath))
        {
            File.Delete(filePath);
        }
        RefreshProfiles();
    }

    /// <summary>
    /// Re-read all profile files from the profiles directory.
    /// </summary>
    public void RefreshProfiles()
    {
        _profiles.Clear();

        if (!Directory.Exists(_profileDirectory)) return;

        foreach (var file in Directory.GetFiles(_profileDirectory, "*.json"))
        {
            try
            {
                var json = File.ReadAllText(file);
                var profile = JsonSerializer.Deserialize<AudioProfile>(json);
                if (profile != null && !string.IsNullOrWhiteSpace(profile.Name))
                {
                    _profiles.Add(profile);
                }
            }
            catch
            {
                // Skip corrupted profile files
            }
        }

        _profiles.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// Remove characters that are invalid for Windows filenames.
    /// </summary>
    private static string SanitizeName(string name)
    {
        var invalidChars = Path.GetInvalidFileNameChars();
        foreach (var c in invalidChars)
        {
            name = name.Replace(c, '_');
        }
        return name.Trim();
    }

    private string GetFilePath(string name)
    {
        return Path.Combine(_profileDirectory, SanitizeName(name) + ".json");
    }
}
