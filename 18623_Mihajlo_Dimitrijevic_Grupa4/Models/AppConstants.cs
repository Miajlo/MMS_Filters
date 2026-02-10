namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public static class AppConstants {


    public static class Paths {
        public const string LogsFolderName = "Logs";
        public const string SettingsFolderName = "Settings";
        public const string AppSettingsFileName = "ApplicationSettings.json";

        public static readonly string AppDataFolder;
        public static readonly string LogsFolderPath;
        public static readonly string SettingsFolderPath;
        public static readonly string AppSettingsFilePath;

        static Paths() {
            AppDataFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppName
            );

            LogsFolderPath = Path.Combine(AppDataFolder, LogsFolderName);
            SettingsFolderPath = Path.Combine(AppDataFolder, SettingsFolderName);
            AppSettingsFilePath = Path.Combine(SettingsFolderPath, AppSettingsFileName);
        }

        public static void EnsureFoldersExist() {
            if (!Directory.Exists(AppConstants.Paths.AppDataFolder))
                Directory.CreateDirectory(AppDataFolder);
            if (!Directory.Exists(AppConstants.Paths.LogsFolderPath))
                Directory.CreateDirectory(AppConstants.Paths.LogsFolderPath);

            if (!Directory.Exists(AppConstants.Paths.SettingsFolderPath))
                Directory.CreateDirectory(AppConstants.Paths.SettingsFolderPath);
        }
    }

    #region CONSTANTS
    public const string AppName = "MMS_Filters";
   
    #endregion

    #region RUNTIME_CONSTANTS

    #endregion

    // Static constructor - runs once before any static members are accessed
    static AppConstants() {
        
    }


}
