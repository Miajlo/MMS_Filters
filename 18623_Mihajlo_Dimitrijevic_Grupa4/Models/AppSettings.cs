using System.Text.Json;
using System.Text.Json.Serialization;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public sealed class AppSettings {
    private static readonly Lazy<AppSettings> _instance =
        new Lazy<AppSettings>(() => new AppSettings());

    public static AppSettings Instance => _instance.Value;
    public ShortcutSettings Shortcuts { get; private set; }
    public LogSettings Logs { get; private set; }
    [JsonConstructor]
    private AppSettings() {
        this.LoadFromJSON();
    }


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

public class AppSettingsData {
    public ShortcutSettings Shortcuts { get; set; }
    public LogSettings Logs { get; set; }
}
