using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.ViewModels;
using Microsoft.Win32;

namespace ExamPilotAI.Views;

public partial class HomeView : UserControl
{
    public HomeView() => InitializeComponent();

    private void StartAiLearning(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { Ai.IsConnected: true })
            MessageBox.Show(Window.GetWindow(this), "Your provider is connected. The AI Learning workspace is planned for M4.",
                "AI Learning", MessageBoxButton.OK, MessageBoxImage.Information);
    }

    private void BrowseFiles(object sender, RoutedEventArgs e)
    {
        if (DataContext is MainViewModel { Study.IsBusy: false } && StudyFilePicker.Browse(Window.GetWindow(this)) is { } files)
            SelectSubject(files);
    }

    private void PreviewFiles(object sender, DragEventArgs e) =>
        StudyFilePicker.SetDropEffect(e, DataContext is MainViewModel { Study.IsBusy: false });

    private void DropFiles(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (e.Data.GetData(DataFormats.FileDrop) is string[] files)
            SelectSubject(files);
    }

    private void SelectSubject(string[] files)
    {
        if (DataContext is not MainViewModel { Study: { IsBusy: false } study } shell)
            return;
        study.PrepareFiles(files);
        shell.NavigateCommand.Execute(shell.Subjects);
    }

    private async void TrySample(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { Study: { IsBusy: false } study } shell)
            return;
        shell.NavigateCommand.Execute(shell.Subjects);
        await study.TrySampleAsync();
    }

    private async void DownloadSample(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel { Study: { IsBusy: false } study })
            return;
        var dialog = new SaveFileDialog
        {
            FileName = DocumentImporter.SampleName, DefaultExt = ".pdf", Filter = "PDF documents|*.pdf", OverwritePrompt = false
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            await study.DownloadSampleAsync(dialog.FileName);
    }
}
