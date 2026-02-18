namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public class LogSettings {

    public bool DoLogging { get; set; }
    public bool DoCleanup { get; set; }
    public TimeSpan? CleanupPeriod { get; set; }

    public static LogSettings Default => GetDefaults();

    public LogSettings() { }

    private static LogSettings GetDefaults() {
        return new LogSettings(){
            DoLogging = true,
            DoCleanup = true,
            CleanupPeriod = null
        };
    }
}
