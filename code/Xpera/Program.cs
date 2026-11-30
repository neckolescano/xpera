namespace Xpera;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        // Every control starts in Inter, even ones made in code, so nothing falls back to the Windows font.
        Application.SetDefaultFont(Typography.Body);

        // If something unexpected goes wrong (the database stops for a moment, a bug), show a calm message
        // instead of the app crashing, and keep it running. The details go to a log file for the developer.
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (sender, e) => ShowError(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (sender, e) => LogError(e.ExceptionObject as Exception);

        Application.Run(new LoginForm());
    }

    private static void ShowError(Exception ex)
    {
        LogError(ex);
        bool database = ex is Microsoft.Data.SqlClient.SqlException || ex.InnerException is Microsoft.Data.SqlClient.SqlException
                        || ex is Microsoft.EntityFrameworkCore.DbUpdateException;
        Form owner = Application.OpenForms.Count > 0 ? Application.OpenForms[Application.OpenForms.Count - 1] : null;
        string message = database
            ? "xpera couldn't reach or save to the database just now. Nothing was half-saved; please try again in a moment."
            : "Something unexpected happened, but your data is safe. Please try again. If it keeps happening, tell the developer.";
        try { Notice.Show(owner, "Something went wrong", message, NoticeKind.Warning); }
        catch { MessageBox.Show(message, "xpera"); }
    }

    // %LOCALAPPDATA%\Xpera\errors.log: when and what, so the developer can find the cause later.
    private static void LogError(Exception ex)
    {
        if (ex == null) return;
        try
        {
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Xpera");
            Directory.CreateDirectory(folder);
            File.AppendAllText(Path.Combine(folder, "errors.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + ex + Environment.NewLine + Environment.NewLine);
        }
        catch (IOException)
        {
        }
    }    
}