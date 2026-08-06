using System.IO;
using System.Text.Json;
using SSHTerminal.Models;

namespace SSHTerminal.Services;

public class SettingsService
{
    private static readonly string AppDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "SSHTerminal");
    private static readonly string ProfilesFile = Path.Combine(AppDir, "profiles.json");
    private static readonly string SettingsFile = Path.Combine(AppDir, "settings.json");

    public AppSettings Settings { get; private set; } = new();
    public List<SshConnectionProfile> Profiles { get; private set; } = new();

    public void Load()
    {
        Directory.CreateDirectory(AppDir);

        if (File.Exists(SettingsFile))
        {
            var json = File.ReadAllText(SettingsFile);
            Settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
        }

        if (File.Exists(ProfilesFile))
        {
            var json = File.ReadAllText(ProfilesFile);
            Profiles = JsonSerializer.Deserialize<List<SshConnectionProfile>>(json) ?? new();
        }
    }

    public void SaveSettings()
    {
        Directory.CreateDirectory(AppDir);
        var json = JsonSerializer.Serialize(Settings, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(SettingsFile, json);
    }

    public void SaveProfiles()
    {
        Directory.CreateDirectory(AppDir);
        var json = JsonSerializer.Serialize(Profiles, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(ProfilesFile, json);
    }

    public void AddProfile(SshConnectionProfile profile)
    {
        Profiles.Add(profile);
        SaveProfiles();
    }

    public void RemoveProfile(string id)
    {
        Profiles.RemoveAll(p => p.Id == id);
        SaveProfiles();
    }

    public void UpdateProfile(SshConnectionProfile profile)
    {
        var idx = Profiles.FindIndex(p => p.Id == profile.Id);
        if (idx >= 0) Profiles[idx] = profile;
        SaveProfiles();
    }
}

public class AppSettings
{
    public string FontFamily { get; set; } = "Cascadia Code";
    public int FontSize { get; set; } = 14;
    public string Theme { get; set; } = "Cyber";
    public bool ShowStatusBar { get; set; } = true;
    public bool EnableAnimations { get; set; } = true;
    public int TabWidth { get; set; } = 4;
    public string DefaultShell { get; set; } = "/bin/bash";
    public int ScrollBackLines { get; set; } = 10000;
}
