using System.Text.Json;
using System.Text.Json.Serialization;
using Piensa.Core.Models;

namespace Piensa.Core.Services;

/// <summary>
/// Atomically persists and loads Piensa user settings in JSON format with resilient fallback.
/// </summary>
public sealed class SettingsStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    public string FilePath { get; }

    public SettingsStore(string? filePath = null)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            FilePath = filePath;
        }
        else
        {
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            FilePath = Path.Combine(appData, "Piensa", "settings.json");
        }
    }

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(FilePath))
            {
                return AppSettings.CreateDefault();
            }

            string json = File.ReadAllText(FilePath);
            if (string.IsNullOrWhiteSpace(json))
            {
                return AppSettings.CreateDefault();
            }

            var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions);
            if (loaded is null)
            {
                return AppSettings.CreateDefault();
            }

            loaded.DisabledLayoutIds ??= [];
            if (loaded.Shortcut is null || !ShortcutBinding.TryValidate(loaded.Shortcut, out _))
            {
                loaded.Shortcut = ShortcutBinding.CapsLockPreset;
            }
            if (loaded.CapsLockHoldMs < 150 || loaded.CapsLockHoldMs > 1500)
            {
                loaded.CapsLockHoldMs = 350;
            }
            return loaded;
        }
        catch
        {
            return AppSettings.CreateDefault();
        }
    }

    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        string? directory = Path.GetDirectoryName(FilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        string tempPath = $"{FilePath}.{Guid.NewGuid():N}.tmp";
        string json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, FilePath, overwrite: true);
    }
}
