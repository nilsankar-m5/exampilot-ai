using System.IO;
using System.Windows;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.AI;
using ExamPilotAI.ViewModels;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI;

public partial class App : Application
{
    private StudyStorage? storage;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        StudyViewModel study;
        try
        {
            study = await Task.Run(() =>
            {
                storage = StudyStorage.Open();
                return new StudyViewModel(storage, storage.Repository.ListSubjects());
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SqliteException or InvalidOperationException)
        {
            MessageBox.Show(
                $"ExamPilot AI could not open its local study library.\n\n{ex.Message}",
                "ExamPilot AI", MessageBoxButton.OK, MessageBoxImage.Warning);
            Shutdown(1);
            return;
        }

        var ai = new AiConnectionViewModel(AiSettingsStore.ForCurrentUser(), new AiProviderFactory());
        MainWindow = new MainWindow(study, ai, new LearningViewModel(storage!, ai, study));
        ShutdownMode = ShutdownMode.OnMainWindowClose;
        MainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        storage?.Dispose();
        base.OnExit(e);
    }
}
