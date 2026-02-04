namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public static class AppConstants {
    #region CONSTANTS
    public const string AppName = "MMS_Filters";
    public const string LogsFolderName = "Logs";
    public const string SettingsFolderName = "Settings";
    public const string ShortcutsFileName = "ShortcutSettings.json";
    #endregion

    #region RUNTIME_CONSTANTS
    public static readonly string AppDataFolder;
    public static readonly string LogsFolderPath;
    public static readonly string SettingsFolderPath;
    public static readonly string ShortcutsFilePath;
    #endregion

    // Static constructor - runs once before any static members are accessed
    static AppConstants() {
        AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppName
        );

        LogsFolderPath = Path.Combine(AppDataFolder, LogsFolderName);
        SettingsFolderPath = Path.Combine(AppDataFolder, SettingsFolderName);
        ShortcutsFilePath = Path.Combine(SettingsFolderPath, ShortcutsFileName);
    }

    public static void EnsureFoldersExist() {
        if (!Directory.Exists(AppConstants.AppDataFolder))
            Directory.CreateDirectory(AppDataFolder);
        if (!Directory.Exists(AppConstants.LogsFolderPath))
            Directory.CreateDirectory(AppConstants.LogsFolderPath);

        if (!Directory.Exists(AppConstants.SettingsFolderPath))
            Directory.CreateDirectory(AppConstants.SettingsFolderPath);
    }
}
