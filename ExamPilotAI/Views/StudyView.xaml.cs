using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using ExamPilotAI.Models;
using ExamPilotAI.ViewModels;

namespace ExamPilotAI.Views;

public partial class StudyView : UserControl
{
    public StudyView() => InitializeComponent();

    public static readonly DependencyProperty SubjectColumnsProperty = DependencyProperty.Register(
        nameof(SubjectColumns), typeof(int), typeof(StudyView), new PropertyMetadata(2));

    public static readonly DependencyProperty ReaderIsWideProperty = DependencyProperty.Register(
        nameof(ReaderIsWide), typeof(bool), typeof(StudyView), new PropertyMetadata(true));

    public int SubjectColumns => (int)GetValue(SubjectColumnsProperty);
    public bool ReaderIsWide => (bool)GetValue(ReaderIsWideProperty);

    private void ResizeLayout(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= 690;
        if (ReaderIsWide && !wide && DataContext is StudyViewModel { Screen: StudyScreen.Topic } study)
            study.ShowChapterContents = false;
        SetValue(SubjectColumnsProperty, e.NewSize.Width >= 600 ? 2 : 1);
        SetValue(ReaderIsWideProperty, wide);
    }

    private void OpenActionMenu(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu } button)
        {
            menu.PlacementTarget = button;
            menu.DataContext = button.DataContext;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }

    private void InitializeReaderLayout(object sender, RoutedEventArgs e)
    {
        if (!ReaderIsWide && DataContext is StudyViewModel study)
            study.ShowChapterContents = false;
    }

    private void PasteMaterial(object sender, RoutedEventArgs e)
    {
        if (DataContext is StudyViewModel { IsBusy: false } study)
            study.StartPasteCommand.Execute(null);
    }

    private void ImportMaterialUrl(object sender, RoutedEventArgs e)
    {
        if (DataContext is StudyViewModel { IsBusy: false } study)
            study.StartUrlCommand.Execute(null);
    }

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
            $"Delete “{subject.Name}”, its study materials and its offline practice items from ExamPilot AI? Original files will be kept.",
            "Delete Subject", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
        if (answer == MessageBoxResult.Yes)
            await study.DeleteConfirmedAsync(subject);
    }

    private void SelectReadingPage(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: StudyViewModel study, SelectedItem: MaterialPage page })
            study.ActivePage = page;
    }

    private async void SelectTopic(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ListBox { DataContext: StudyViewModel { IsBusy: false, Screen: StudyScreen.Topic } study,
                               SelectedItem: StudyTopic topic } && topic.Id != study.ReadingTopic?.Id)
            await study.StudyTopicCommand.ExecuteAsync(topic);
    }

    private void ResetReadingScroll(object sender, DataTransferEventArgs e)
    {
        for (DependencyObject? parent = this; parent is not null; parent = VisualTreeHelper.GetParent(parent))
            if (parent is ScrollViewer scroll)
            {
                scroll.ScrollToTop();
                return;
            }
    }

    private async void AddChapter(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study)
            return;
        var editor = new StudyOutlineEntryWindow("Add Chapter", "") { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() == true)
            await study.AddChapterAsync(editor.EntryTitle);
    }

    private async void RenameChapter(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study ||
            sender is not FrameworkElement { DataContext: StudyChapter chapter })
            return;
        var editor = new StudyOutlineEntryWindow("Rename Chapter", chapter.Title) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() == true)
            await study.RenameChapterAsync(chapter.Id, editor.EntryTitle);
    }

    private async void RenameTopic(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study ||
            sender is not FrameworkElement { DataContext: StudyTopic topic })
            return;
        var editor = new StudyOutlineEntryWindow("Rename Topic", topic.Title) { Owner = Window.GetWindow(this) };
        if (editor.ShowDialog() == true)
            await study.RenameTopicAsync(topic.Id, editor.EntryTitle);
    }

    private async void AddTopic(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study ||
            sender is not FrameworkElement { DataContext: StudyChapter chapter })
            return;
        var editor = new StudyOutlineEntryWindow("Add Topic", "", study.Materials, chapter.MaterialId, study.ReadOutlinePagesAsync)
        {
            Owner = Window.GetWindow(this)
        };
        if (editor.ShowDialog() == true)
            await study.AddTopicAsync(chapter.Id, editor.EntryTitle, editor.SelectedMaterialId, editor.SelectedSpan);
    }

    private async void DeleteChapter(object sender, RoutedEventArgs e)
    {
        if (DataContext is StudyViewModel { IsBusy: false } study && sender is FrameworkElement { DataContext: StudyChapter chapter } &&
            Confirm("Delete Chapter", $"Delete “{chapter.Title}”, its topics and their personal notes? Source material will be kept."))
            await study.DeleteChapterAsync(chapter.Id);
    }

    private async void DeleteTopic(object sender, RoutedEventArgs e)
    {
        if (DataContext is StudyViewModel { IsBusy: false } study && sender is FrameworkElement { DataContext: StudyTopic topic } &&
            Confirm("Delete Topic", $"Delete “{topic.Title}” and its personal notes? Source material will be kept."))
            await study.DeleteTopicAsync(topic.Id);
    }

    private async void RemoveMaterial(object sender, RoutedEventArgs e) => await ChangeMaterialAsync(sender, deleteCopy: false);

    private async void DeleteStoredCopy(object sender, RoutedEventArgs e) => await ChangeMaterialAsync(sender, deleteCopy: true);

    private async Task ChangeMaterialAsync(object sender, bool deleteCopy)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study || sender is not Button { DataContext: Material material })
            return;
        var title = deleteCopy ? "Delete Stored Copy" : "Remove from Subject";
        var message = deleteCopy
            ? $"Delete the copy of “{material.Name}” stored by ExamPilot AI? It will be removed from active study and AI retrieval. Original files, learning history and citation excerpts will be kept."
            : $"Remove “{material.Name}” from active study and AI retrieval? The stored copy, original files and learning history will be kept.";
        if (Confirm(title, message))
            await study.RemoveMaterialAsync(material, deleteCopy, confirmed: true);
    }

    private bool Confirm(string title, string message) =>
        MessageBox.Show(Window.GetWindow(this), message, title, MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;
}
