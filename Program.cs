using System;
using System.IO;
using System.Windows.Forms;

namespace WindowsMicrophoneChecker;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, args) => HandleStartupException(args.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            if (args.ExceptionObject is Exception exception)
            {
                HandleStartupException(exception);
            }
        };

        try
        {
            TryDeleteStartupLog();
            ApplicationConfiguration.Initialize();
            Application.Run(new MainForm());
        }
        catch (Exception exception)
        {
            HandleStartupException(exception);
        }
    }

    private static void TryDeleteStartupLog()
    {
        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "startup-error.log");
            if (File.Exists(logPath))
            {
                File.Delete(logPath);
            }
        }
        catch
        {
            // Best effort only.
        }
    }

    private static void HandleStartupException(Exception exception)
    {
        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "startup-error.log");
            File.WriteAllText(logPath, exception.ToString());
        }
        catch
        {
            // Best effort only.
        }

        MessageBox.Show(
            exception.ToString(),
            "Windows Mikrofon Checker - Startfehler",
            MessageBoxButtons.OK,
            MessageBoxIcon.Error);
    }
}
