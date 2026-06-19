using _18623_Mihajlo_Dimitrijevic_Grupa4.Models;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4; 
internal static class Program {
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main() {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();

        AppConstants.Paths.EnsureFoldersExist();
        AppSettings.Instance.LoadFromJSON();

        Application.Run(new MainForm());
    }
}