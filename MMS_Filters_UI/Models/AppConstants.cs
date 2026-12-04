namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

/// <summary>
/// Class that manages cosntants shared accross whole application
/// </summary>

public static class AppConstants {
    /// <summary>
    /// Class that manages path and folder name constants
    /// Folder names are made to be const so they are trully constant
    /// Paths are static readonly so they are initilaised one time depedning on where
    /// <see cref="Environment.SpecialFolder"/> is, tho for this application it does not matter much,
    /// since it is windows forms and will not be able to be used on other operating systems
    /// </summary>
    public static class Paths {
        /// <summary>
        /// Name for the folder that holds log files for all actions that happen in the application
        /// </summary>
        public const string LogsFolderName = "Logs";
        /// <summary>
        /// Name for the folder that holds settings file
        /// </summary>
        public const string SettingsFolderName = "Settings";
        /// <summary>
        /// Name for the settings file
        /// </summary>
        public const string AppSettingsFileName = "ApplicationSettings.json";

        /// <summary>
        /// Path to the folder that holds all files and subfolders for the application
        /// </summary>
        public static readonly string AppDataFolder;
        /// <summary>
        /// Path to the logs folder inside the application folder
        /// </summary>
        public static readonly string LogsFolderPath;
        /// <summary>
        /// Path to the setings folder inside application folder
        /// </summary>
        public static readonly string SettingsFolderPath;
        /// <summary>
        /// Path to the file that holds settings
        /// </summary>
        public static readonly string AppSettingsFilePath;

        static Paths() {
            AppDataFolder = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                AppName
            );

            LogsFolderPath = Path.Combine(AppDataFolder,
                                          LogsFolderName);

            SettingsFolderPath = Path.Combine(AppDataFolder,
                                              SettingsFolderName);

            AppSettingsFilePath = Path.Combine(SettingsFolderPath,
                                               AppSettingsFileName);
        }

        /// <summary>
        /// This function will run 1 time on startup and ensure all folders and files exist  nececary for
        /// correct running of the application exist        
        /// </summary>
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
    /// <summary>
    /// Name of the application used for labels in the app itself as well as folder names that hold settings and metadata
    /// </summary>
    public const string AppName = "MMS_Filters";
   
    #endregion

    #region RUNTIME_CONSTANTS

    #endregion

    // Static constructor - runs once before any static members are accessed
    static AppConstants() {
        
    }


}
