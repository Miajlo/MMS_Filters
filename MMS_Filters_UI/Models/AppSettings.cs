using System.Diagnostics.CodeAnalysis;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Xml.Linq;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

/// <summary>
/// Singleton containter for stroing application settings such as
/// <see cref="ShortcutSettings"/> for shortucs customsiation
/// <see cref="LogSettings"/> for logging settings and cleanup of logs
/// </summary>
/// <remarks>
/// During creation of singleton instance it will attempt to load setting from .json file 
/// at <see cref="Environment.SpecialFolder.LocalApplicationData"/> folder inside ./settings folder
/// If it is to fail to load an setting it will load default values
/// </remarks>
public sealed class AppSettings {
    private static readonly Lazy<AppSettings> _instance =
        new Lazy<AppSettings>(() => new AppSettings());
    /// <summary>
    /// Return instance of Singleton <see cref="AppSettings"/> class to be used accross the app
    /// Uses <see cref="Lazy{T}"/> for thread safe creation of instance
    /// </summary>
    public static AppSettings Instance => _instance.Value;

    /// <summary>
    /// Returns current shortcut settings used by the application
    /// </summary>
    public ShortcutSettings Shortcuts { get; private set; }
    /// <summary>
    /// Returns current settins of logging used by application for saving and cleaning up old logs
    /// </summary>
    public LogSettings Logs { get; private set; }

    [JsonConstructor]
    private AppSettings() {        
        this.LoadFromJSON();
    }

    /// <summary>
    /// DeSerializes the current app settings from a JSON file at the configured path.
    /// </summary>
    /// <remarks>
    /// If an error occurs during deserialsation, such as invalid values being present, missing values, missing file,
    /// function will load default settings using 
    /// </remarks>
    
    [MemberNotNull(nameof(Shortcuts), nameof(Logs))]
    public void LoadFromJSON() {
        try {
            if (File.Exists(AppConstants.Paths.AppSettingsFilePath)) {
                string json = File.ReadAllText(AppConstants.Paths.AppSettingsFilePath);

                // Deserialize directly into this instance
                var loaded = JsonSerializer.Deserialize<AppSettingsData>(json);

                this.Shortcuts = loaded?.Shortcuts ?? ShortcutSettings.Default;
                this.Logs= loaded?.Logs?? LogSettings.Default;
                //Display = loaded?.Display ?? new DisplaySettings();
            } 
            else {
                Shortcuts = ShortcutSettings.Default;
                Logs = LogSettings.Default;
                //Display = new DisplaySettings();
                this.SaveToJSON();
            }
        }
        catch {
            Shortcuts = ShortcutSettings.Default;
            Logs = LogSettings.Default;
            SaveToJSON();
            //Display = new DisplaySettings();
        }
    }
    /// <summary>
    /// Serializes the current app settings to a JSON file at the configured path.
    /// </summary>
    /// <exception cref="Exception">Displays a message box if serialization or file writing fails.</exception>
    public void SaveToJSON() {
        try {
            var data = new AppSettingsData {
                Shortcuts = this.Shortcuts,
                Logs = this.Logs
            };

            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(data, options);
            File.WriteAllText(AppConstants.Paths.AppSettingsFilePath, json);
        }
        catch (Exception ex) {
            MessageBox.Show($"Failed to save settings: {ex.Message}");
        }
    }
}
/// <summary>
/// Small wrapper to keep all settings in one place easily accesible during coding
/// Not strictly nececary
/// </summary>
public class AppSettingsData {
    /// <summary>
    /// This attribute is used to access shortcut settings
    /// </summary>
    public required ShortcutSettings Shortcuts { get; set; }

    /// <summary>
    /// This attribute is used to access logging setings
    /// </summary>
    public required LogSettings Logs { get; set; }
}
