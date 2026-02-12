using System.Drawing.Text;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4.Models;
public class LogSettings {

    public bool DoLogging { get; private set; }
    public bool DoCleanup { get; private set; }
    public TimeSpan? CleanupPeriod { get; private set; }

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
