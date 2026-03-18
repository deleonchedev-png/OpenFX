using System.IO;
using System.Text.Json;
using OpenFX.Presentation.Wpf.Services;

namespace OpenFX.Presentation.Wpf.Services;

public class ThemeSettingsService
{
    private readonly string _settingsPath;
    private ThemeSettings _settings = new();

    public ThemeSettingsService(string settingsPath)
    {
        _settingsPath = settingsPath;
        LoadSettings();
    }

    public ThemeSettings Settings => _settings;

    public event EventHandler<ThemeSettings>? SettingsChanged;

    public bool IsDarkMode
    {
        get => _settings.IsDarkMode;
        set
        {
            if (_settings.IsDarkMode != value)
            {
                _settings.IsDarkMode = value;
                SaveSettings();
                SettingsChanged?.Invoke(this, _settings);
            }
        }
    }

    private void LoadSettings()
    {
        try
        {
            if (File.Exists(_settingsPath))
            {
                var json = File.ReadAllText(_settingsPath);
                _settings = JsonSerializer.Deserialize<ThemeSettings>(json) ?? new ThemeSettings();
            }
        }
        catch (Exception)
        {
            _settings = new ThemeSettings();
        }
    }

    private void SaveSettings()
    {
        try
        {
            var directory = Path.GetDirectoryName(_settingsPath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
            {
                Directory.CreateDirectory(directory);
            }

            var json = JsonSerializer.Serialize(_settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(_settingsPath, json);
        }
        catch (Exception)
        {
            // Silently fail - settings will be reset on next restart
        }
    }
}

public class ThemeSettings
{
    public bool IsDarkMode { get; set; } = true;
    public string AccentColor { get; set; } = "#58A6FF";
    public bool EnableAnimations { get; set; } = true;
    public double AnimationDuration { get; set; } = 0.3;
}
