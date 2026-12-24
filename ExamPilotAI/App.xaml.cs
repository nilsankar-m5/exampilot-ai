using System.IO;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.AI;
using ExamPilotAI.ViewModels;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI;

public partial class App : Application
{
    static App()
    {
        // A shared routed policy also covers keyed styles and controls in popup templates.
        foreach (var type in new[] { typeof(ButtonBase), typeof(ListBoxItem), typeof(ComboBox),
                     typeof(MenuItem), typeof(Hyperlink), typeof(TextBoxBase), typeof(PasswordBox) })
            EventManager.RegisterClassHandler(type, Mouse.QueryCursorEvent, new QueryCursorEventHandler(SetControlCursor));
    }

    private static void SetControlCursor(object sender, QueryCursorEventArgs args)
    {
        // The innermost control wins, especially an editable ComboBox's text field.
        if (sender is RepeatButton) return;
        var enabled = sender is UIElement element ? element.IsEnabled : ((ContentElement)sender).IsEnabled;
        args.Cursor = !enabled ? Cursors.Arrow :
            sender is TextBoxBase or PasswordBox ? Cursors.IBeam : Cursors.Hand;
        args.Handled = true;
    }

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
