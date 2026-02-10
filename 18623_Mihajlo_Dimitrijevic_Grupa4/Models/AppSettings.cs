using System.Text.Json;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public sealed class AppSettings {
    private static readonly Lazy<AppSettings> _instance =
        new Lazy<AppSettings>(() => new AppSettings());

    public static AppSettings Instance => _instance.Value;
    public ShortcutSettings Shortcuts { get; private set; }

    private AppSettings() {
        this.Shortcuts = new();


        this.LoadFromJSON();
    }


    public void LoadFromJSON() {
        try {
            if (File.Exists(AppConstants.Paths.AppSettingsFilePath)) {
                string json = File.ReadAllText(AppConstants.Paths.AppSettingsFilePath);

                // Deserialize directly into this instance
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);

                Shortcuts = loaded?.Shortcuts ?? ShortcutSettings.Default;
                //Logging = loaded?.Logging ?? new LoggingSettings();
                //Display = loaded?.Display ?? new DisplaySettings();
            } else {
                Shortcuts = new ShortcutSettings();
                //Logging = new LoggingSettings();
                //Display = new DisplaySettings();
                this.SaveToJSON();
            }
        }
        catch {
            Shortcuts = ShortcutSettings.Default;
            //Logging = new LoggingSettings();
            //Display = new DisplaySettings();
        }
    }

    public void SaveToJSON() {
        try {
            // Serialize this instance directly
            var options = new JsonSerializerOptions { WriteIndented = true };
            string json = JsonSerializer.Serialize(this, options);
            File.WriteAllText(AppConstants.Paths.AppSettingsFilePath, json);
        }
        catch (Exception ex) {
            MessageBox.Show($"Failed to save settings: {ex.Message}");
        }
    }
}
