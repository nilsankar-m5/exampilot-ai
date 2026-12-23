using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.Models;
using ExamPilotAI.ViewModels;

namespace ExamPilotAI.Views;

public partial class StudyView : UserControl
{
    public StudyView() => InitializeComponent();

    private async void BrowseFiles(object sender, RoutedEventArgs e)
    {
        if (DataContext is StudyViewModel { IsBusy: false } study && StudyFilePicker.Browse(Window.GetWindow(this)) is { } files)
            await study.ImportFilesAsync(files);
    }

    private void PreviewFiles(object sender, DragEventArgs e) =>
        StudyFilePicker.SetDropEffect(e, DataContext is StudyViewModel { IsBusy: false });

    private async void DropFiles(object sender, DragEventArgs e)
    {
        e.Handled = true;
        if (DataContext is StudyViewModel { IsBusy: false } study && e.Data.GetData(DataFormats.FileDrop) is string[] files)
            await study.ImportFilesAsync(files);
    }

    private async void DeleteSubject(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false, ActiveSubject: { } subject } study)
            return;

        var answer = MessageBox.Show(Window.GetWindow(this),
            $"Delete “{subject.Name}” and its {subject.MaterialCountLabel} from ExamPilot AI? Original files will be kept.",
            "Delete Subject", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer == MessageBoxResult.Yes)
            await study.DeleteConfirmedAsync(subject);
    }

    private void SelectReadingPage(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: StudyViewModel study, SelectedItem: MaterialPage page })
            study.ActivePage = page;
    }
}
