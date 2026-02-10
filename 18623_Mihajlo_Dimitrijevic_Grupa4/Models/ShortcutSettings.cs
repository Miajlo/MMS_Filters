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

    public static List<ApplicationShortcut> ToList() {

        return _shortcuts.Select(ParseShortcut).ToList();
    }

    public static ApplicationShortcut ParseShortcut(KeyValuePair<Keys, AppOperation> kvp) {        
        var keys = kvp.Key;
        var ctrl = (keys & Keys.Control) == Keys.Control;
        var shift = (keys & Keys.Shift) == Keys.Shift;

        // Remove modifiers to get the actual key
        var actualKey = keys & ~Keys.Control & ~Keys.Shift;
        var keyChar = actualKey.ToString()[0];

        return new ApplicationShortcut(keyChar, ctrl, shift, kvp.Value);
    }

    public static Keys ComposeKeys(ApplicationShortcut shortcut) {
        Keys keys = (Keys)shortcut.Key;

        if (shortcut.Ctrl) {
            keys |= Keys.Control;
        }

        if (shortcut.Shift) {
            keys |= Keys.Shift;
        }

        return keys;
    }

    public static void LoadFromJSON() {
        try {
            if (File.Exists(AppConstants.Paths.ShortcutsFilePath)) {
                var json = File.ReadAllText(AppConstants.Paths.ShortcutsFilePath);
                var test =JsonSerializer.Deserialize<Dictionary<Keys, AppOperation>>(json);

                if (test is null) {
                    GetDefaults();
                    return;
                }
                _shortcuts = test;
            } 
            else {
                _shortcuts = GetDefaults();
                SaveToJSON();
            }
        }
        catch (Exception ex) {
            Console.WriteLine($"Error loading shortcuts: {ex.Message}");
            _shortcuts = GetDefaults();
        }
    }

    public static void SaveToJSON() {
        try {
            if(!Directory.Exists(AppConstants.Paths.SettingsFolderPath))
                Directory.CreateDirectory(AppConstants.Paths.SettingsFolderPath);

            var json = JsonSerializer.Serialize(_shortcuts, new JsonSerializerOptions {
                WriteIndented = true
            });
            File.WriteAllText(AppConstants.Paths.ShortcutsFilePath, json);
        }
        catch (Exception ex) {
            Console.WriteLine($"Error saving shortcuts: {ex.Message}");
        }
    }

    public static void ResetToDefaults() {
        _shortcuts = GetDefaults();
        SaveToJSON();
    }

    public static bool TryGetOperation(Keys keyData, out AppOperation operation) {
        if (_shortcuts == null)
            LoadFromJSON();

        return _shortcuts!.TryGetValue(keyData, out operation);
    }

    public static bool TryFindShortcutKeys(AppOperation operation, out Keys? key) {
        Keys kVal = _shortcuts.Where(kvp => kvp.Value == operation)
                         .Select(kvp => kvp.Key)
                         .FirstOrDefault();

        if(kVal == Keys.None) {
            key = null;
            return false;
        }

        key = kVal;

        return true;
    }

    public static bool TryFindApplicationShortcut(AppOperation operation, out ApplicationShortcut? key) {
        ApplicationShortcut? kVal = _shortcuts.Where(kvp => kvp.Value == operation)
                                              .Select(ParseShortcut)
                                              .FirstOrDefault();

        if (kVal is null) {
            key = null;
            return false;
        }

        key = kVal;

        return true;
    }

    public static bool TrySetShortcut(ApplicationShortcut oldShortcut, Keys newShortcut) {
        var key = ComposeKeys(oldShortcut);

        if (!_shortcuts.TryGetValue(key, out var operation))
            return false;

        if (!_shortcuts.Remove(key))
            return false;


        _shortcuts[newShortcut] = oldShortcut.Operation;

        return true;
    }

}
