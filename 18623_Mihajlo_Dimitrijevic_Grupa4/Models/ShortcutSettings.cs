using ImageServiceLibrary.Models;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

/// <summary>
/// Class that is used to store shortcuts for application settings in from <see cref="Dictionary{Keys, AppOperation}"/>
/// Where TKey is <see cref="Keys"/> and TValue is <see cref="AppOperation"/>
/// so we can get what action a certain keybind does, and easily check if multiple keybind registration is done
/// </summary>
public class ShortcutSettings {
    [JsonInclude]
    private Dictionary<Keys, AppOperation> _shortcuts;


    public ShortcutSettings() {
        this._shortcuts = [];
    }
    public ShortcutSettings(Dictionary<Keys, AppOperation> shortcuts) {
        this._shortcuts = shortcuts;
    }

    /// <summary>
    /// Helper that returns default values for settings, will be called if settings file is not present or in invalid format
    /// and always in first startup of the application
    /// </summary>
    public static ShortcutSettings Default => new ShortcutSettings(GetDefaults());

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

    /// <summary>
    /// Returns <see cref=""/>
    /// </summary>
    /// <returns>A <see cref="List{ApplicationShortcut}"/> of shortcuts.</returns>
    public List<ApplicationShortcut> ToList() {

        return this._shortcuts.Select(ParseShortcut).ToList();
    }

    public ApplicationShortcut ParseShortcut(KeyValuePair<Keys, AppOperation> kvp) {        
        var keys = kvp.Key;
        var ctrl = (keys & Keys.Control) == Keys.Control;
        var shift = (keys & Keys.Shift) == Keys.Shift;

        // Remove modifiers to get the actual key
        var actualKey = keys & ~Keys.Control & ~Keys.Shift;

        return new ApplicationShortcut(actualKey, ctrl, shift, kvp.Value);
    }


    public Keys ComposeKeys(ApplicationShortcut shortcut) {
        Keys keys = (Keys)shortcut.Key;

        if (shortcut.Ctrl)
            keys |= Keys.Control;
        

        if (shortcut.Shift)
            keys |= Keys.Shift;        

        return keys;
    }

    //public  void LoadFromJSON() {
    //    try {
    //        if (File.Exists(AppConstants.Paths.ShortcutsFilePath)) {
    //            var json = File.ReadAllText(AppConstants.Paths.ShortcutsFilePath);
    //            var test =JsonSerializer.Deserialize<Dictionary<Keys, AppOperation>>(json);

    //            if (test is null) {
    //                GetDefaults();
    //                return;
    //            }
    //            _shortcuts = test;
    //        } 
    //        else {
    //            _shortcuts = GetDefaults();
    //            SaveToJSON();
    //        }
    //    }
    //    catch (Exception ex) {
    //        Console.WriteLine($"Error loading shortcuts: {ex.Message}");
    //        _shortcuts = GetDefaults();
    //    }
    //}

    //public static void SaveToJSON() {
    //    try {
    //        if(!Directory.Exists(AppConstants.Paths.SettingsFolderPath))
    //            Directory.CreateDirectory(AppConstants.Paths.SettingsFolderPath);

    //        var json = JsonSerializer.Serialize(_shortcuts, new JsonSerializerOptions {
    //            WriteIndented = true
    //        });
    //        File.WriteAllText(AppConstants.Paths.ShortcutsFilePath, json);
    //    }
    //    catch (Exception ex) {
    //        Console.WriteLine($"Error saving shortcuts: {ex.Message}");
    //    }
    //}

    /// <summary>
    /// Resets all values to defaults
    /// </summary>
    public void ResetToDefaults() {
        _shortcuts = GetDefaults();
        //SaveToJSON();
    }

    /// <summary>
    /// Returns true if operation mapped to certain keybind is found and false otherwise
    /// while the output value of operation will be midified in operation param
    /// </summary>
    /// <param name="keyData">This parameter represents value of keybind we want to use to find action mapped to it</param>
    /// <param name="operation">This parameter is the output value of action mapped to <see cref="Keys"/> or null if no action is found </param>
    /// <returns>Returns Returns <see langword="true"/> if action mapped to a keybind is found,
    /// or <see langword="false"/> if no action coresponding to input keybind parameter is found</returns>
    public bool TryGetOperation(Keys keyData, out AppOperation operation) {                  
        return _shortcuts!.TryGetValue(keyData, out operation);
    }

    /// <summary>
    /// Finds what keybind is used for a action, application operation and sets it's value as the
    /// <see langword="out"/> parameter, second parameter
    /// </summary>
    /// <param name="operation">This parameter will be used to search operations to find keybind that coresponds to it</param>
    /// <param name="key">This parameter represents output value it will be set to keybind value mapped to it or <see langword="null"/> 
    /// if that operation is not mapped to a keybind</param>
    /// <returns>Returns Returns <see langword="true"/> if action mapped to a keybind is found,
    /// or <see langword="false"/> if no action coresponding to input keybind parameter is found</returns>
    public bool TryFindShortcutKeys(AppOperation operation, out Keys? key) {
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

    public bool TryFindApplicationShortcut(AppOperation operation, out ApplicationShortcut? key) {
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

    /// <summary>
    /// Tries to assign operation to a keybind given as parameters and returns <see langword="bool"/>
    /// as a way to notify user if it succeded
    /// </summary>
    /// <param name="oldShortcut">This parameter represents keybind and operation pair that will be updated</param>
    /// <param name="newShortcut">This parameter represents new keybind a action will be mapped to</param>
    /// <returns>Returns Returns <see langword="true"/> if action mapped to a keybind is updated or added,
    /// or <see langword="false"/> it fails if the original  keybind is not found for a action</returns>
    public bool TrySetShortcut(ApplicationShortcut oldShortcut, Keys newShortcut) {
        var key = ComposeKeys(oldShortcut);

        if (!_shortcuts.TryGetValue(key, out var operation))
            return false;

        if (!_shortcuts.Remove(key))
            return false;


        _shortcuts[newShortcut] = oldShortcut.Operation;

        return true;
    }

}
