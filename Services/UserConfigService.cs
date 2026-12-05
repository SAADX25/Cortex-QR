using System;
using System.IO;
using System.Text;
using System.Text.Json;
using CortexQR.Models;
using CortexQR.Services.Interfaces;

namespace CortexQR.Services;

public sealed class UserConfigService : IUserConfigService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _settingsPath;
    private readonly string _legacyConfigPath;

    public UserConfigService()
    {
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        _settingsPath = Path.Combine(appData, "CortexQR", "settings.json");
        _legacyConfigPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "config.txt");
    }

    public UserSettings Load()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                string json = File.ReadAllText(_settingsPath, Encoding.UTF8);
                UserSettings? settings = JsonSerializer.Deserialize<UserSettings>(json, JsonOptions);
                if (settings != null)
                {
                    string validLogo = !string.IsNullOrWhiteSpace(settings.LastLogoPath) && File.Exists(settings.LastLogoPath)
                        ? settings.LastLogoPath
                        : string.Empty;

                    return settings with { LastLogoPath = validLogo };
                }
            }

            // Migrate legacy config.txt if present
            if (File.Exists(_legacyConfigPath))
            {
                string legacyLogo = File.ReadAllText(_legacyConfigPath).Trim();
                if (File.Exists(legacyLogo))
                    return new UserSettings(legacyLogo, ExportScaleIndex: 1, PreviewBackdrop: "Dark");
            }
        }
        catch
        {
            // Ignore malformed settings
        }

        return new UserSettings(string.Empty, ExportScaleIndex: 1, PreviewBackdrop: "Dark");
    }

    public void Save(UserSettings settings)
    {
        try
        {
            string? dir = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(_settingsPath, json, Encoding.UTF8);
        }
        catch
        {
            // Non-fatal persistence failure
        }
    }
}
