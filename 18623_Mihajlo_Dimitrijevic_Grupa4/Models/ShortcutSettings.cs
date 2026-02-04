using ImageServiceLibrary.Models;
using System.Text.Json;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models; 
public static class ShortcutSettings {

    private static Dictionary<Keys, AppOperation> _shortcuts;


    private static Dictionary<Keys, AppOperation> GetDefaults() {
        return new Dictionary<Keys, AppOperation>
        {
            { Keys.Control | Keys.O, AppOperation.OPEN_IMAGE },
            { Keys.Control | Keys.S, AppOperation.SAVE_FILE },
            { Keys.Control | Keys.Shift | Keys.S, AppOperation.SAVE_FILE_AS },                        
            { Keys.Control | Keys.Z, AppOperation.UNDO },
            { Keys.Control | Keys.Y, AppOperation.REDO },
            { Keys.Control | Keys.C, AppOperation.CONTRAST_FILTER },            
            { Keys.Control | Keys.R, AppOperation.REMOVE_IMAGE },
            { Keys.Control | Keys.K, AppOperation.KUWAHARA_FILTER },
            { Keys.Control | Keys.P, AppOperation.PIXELATE_FILTER },
            { Keys.Control | Keys.H, AppOperation.SHARPEN_FILTER }
        };
    }


    public static void Load() {
        try {
            if (File.Exists(AppConstants.ShortcutsFilePath)) {
                var json = File.ReadAllText(AppConstants.ShortcutsFilePath);
                _shortcuts = JsonSerializer.Deserialize<Dictionary<Keys, AppOperation>>(json);
            } 
            else {
                _shortcuts = GetDefaults();
                Save();
            }
        }
        catch (Exception ex) {
            Console.WriteLine($"Error loading shortcuts: {ex.Message}");
            _shortcuts = GetDefaults();
        }
    }

    public static void Save() {
        try {
            if(!Directory.Exists(AppConstants.SettingsFolderPath))
                Directory.CreateDirectory(AppConstants.SettingsFolderPath);

            var json = JsonSerializer.Serialize(_shortcuts, new JsonSerializerOptions {
                WriteIndented = true
            });
            File.WriteAllText(AppConstants.ShortcutsFilePath, json);
        }
        catch (Exception ex) {
            Console.WriteLine($"Error saving shortcuts: {ex.Message}");
        }
    }

    public static void ResetToDefaults() {
        _shortcuts = GetDefaults();
        Save();
    }

    public static bool TryGetOperation(Keys keyData, out AppOperation operation) {
        if (_shortcuts == null)
            Load();

        return _shortcuts!.TryGetValue(keyData, out operation);
    }
}
