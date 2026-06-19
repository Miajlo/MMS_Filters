namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;


/// <summary>
/// Stores settings that application uses for managing logs
/// It can set wether logs should be saved or only stored in memory during active application session
/// </summary>
/// <remarks>
/// 
/// </remarks>
public class LogSettings {
    /// <summary>
    /// Flag that enables or disables saving logs on disk
    /// </summary>
    public bool DoLogging { get; set; }
    /// <summary>
    /// Flag that enables or disables cleanup of old logs files
    /// </summary>
    public bool DoCleanup { get; set; }
    /// <summary>
    /// Determines what files will be deleted, any file older that current DateTime - DateCreated will be removed
    /// </summary>
    /// <remarks>
    /// If <see cref="DoCleanup"/> flag is set this property will not have any effects
    /// </remarks>
    public TimeSpan? CleanupPeriod { get; set; }


    /// <summary>
    /// Returns default settings for logging
    /// </summary>
    public static LogSettings Default => GetDefaults();

    /// <summary>
    /// Empty consturctor used in developmnet to prevent JSON errors
    /// </summary>
    public LogSettings() { }

    private static LogSettings GetDefaults() {
        return new LogSettings(){
            DoLogging = true,
            DoCleanup = true,
            CleanupPeriod = null
        };
    }
}
