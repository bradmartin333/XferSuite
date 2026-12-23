using System;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace XferSuite
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        /// <param name="args">Inlinepositions files to open in Inline Positions, merged</param>
        [STAThread]
        static void Main(string[] args)
        {
            // Errors are reported with a message and a log entry instead of the default crash dialog
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += Application_ThreadException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainMenu(args));
        }

        private static readonly string LogPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "XferSuite", "error.log");

        private const long MaxLogBytes = 1024 * 1024;

        private static void Application_ThreadException(object sender, ThreadExceptionEventArgs e)
        {
            ReportError(e.Exception, "XferSuite can keep running, but the last action did not finish.");
        }

        private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            ReportError(e.ExceptionObject as Exception, "XferSuite has to close.");
        }

        private static void ReportError(Exception ex, string outcome)
        {
            string logNote = WriteLog(ex)
                ? $"Details were saved to {LogPath}"
                : "Details could not be saved to the log file.";

            try
            {
                MessageBox.Show(
                    $"Something went wrong: {ex?.Message ?? "unknown error"}\n\n{outcome}\n\n{logNote}",
                    "XferSuite", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch
            {
                // Nothing more can be done if the message can't be shown
            }
        }

        /// <returns>True if the error was written to the log file</returns>
        private static bool WriteLog(Exception ex)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(LogPath));

                // Keep one older log so the file can't grow without limit
                FileInfo log = new FileInfo(LogPath);
                if (log.Exists && log.Length > MaxLogBytes)
                {
                    string old = Path.ChangeExtension(LogPath, ".old.log");
                    File.Delete(old);
                    log.MoveTo(old);
                }

                File.AppendAllText(LogPath,
                    $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] XferSuite {MainMenu.MajorVersion}.{MainMenu.MinorVerson}{Environment.NewLine}" +
                    $"{ex}{Environment.NewLine}{Environment.NewLine}");
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
