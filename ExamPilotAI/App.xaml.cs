using System.IO;
using System.Windows;
using ExamPilotAI.Data;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        try
        {
            await Task.Run(() => new StudyDatabase(StudyDatabase.GetDefaultPath()).Initialize());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException or InvalidOperationException)
        {
            MessageBox.Show(
                $"ExamPilot AI could not open its local database in Documents.\n\n{ex.Message}",
                "ExamPilot AI", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }

        MainWindow = new MainWindow();
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
    }
}
