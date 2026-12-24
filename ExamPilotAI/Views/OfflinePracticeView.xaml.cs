using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using ExamPilotAI.Models;
using ExamPilotAI.ViewModels;

namespace ExamPilotAI.Views;

public partial class OfflinePracticeView : UserControl
{
    private StudyViewModel? study;
    private OfflinePracticeViewModel? practice;
    private (long Subject, long? Topic, IReadOnlyList<StudyChapter> Outline)? displayed;

    public OfflinePracticeView() => InitializeComponent();

    private async void LoadScope(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel workspace || ReferenceEquals(study, workspace))
            return;
        study = workspace;
        practice = workspace.CreatePracticeWorkspace();
        Surface.DataContext = practice;
        workspace.PropertyChanged += ScopeChanged;
        await SyncScopeAsync();
    }

    private void UnloadScope(object sender, RoutedEventArgs e)
    {
        if (study is not null)
            study.PropertyChanged -= ScopeChanged;
        study = null;
        displayed = null;
    }

    private async void ScopeChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(StudyViewModel.IsBusy) or nameof(StudyViewModel.ReadingTopic) or nameof(StudyViewModel.Chapters))
            await SyncScopeAsync();
    }

    private Task SyncScopeAsync()
    {
        if (study is not { IsBusy: false, ActiveSubject: { } subject } || practice is null)
            return Task.CompletedTask;
        var reading = study.Screen == StudyScreen.Topic;
        var topic = reading ? study.ReadingTopic : null;
        var selection = (subject.Id, topic?.Id, study.Chapters);
        if (displayed == selection)
            return Task.CompletedTask;
        displayed = selection;
        return practice.OpenAsync(subject, study.Chapters, reading ? study.ReadingChapter : null, topic);
    }

    private async void DeleteItem(object sender, RoutedEventArgs e)
    {
        if (practice is not { Busy: false, Current: { } item })
            return;
        if (MessageBox.Show(Window.GetWindow(this), "Delete this saved practice item?", "Delete Practice Item",
            MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes)
            await practice.DeleteAsync(item);
    }

    private void OpenManagementMenu(object sender, RoutedEventArgs e)
    {
        if (sender is Button { ContextMenu: { } menu } button)
        {
            menu.DataContext = button.DataContext;
            menu.PlacementTarget = button;
            menu.Placement = PlacementMode.Bottom;
            menu.IsOpen = true;
        }
    }

    private async void OpenSavedMcqs(object sender, RoutedEventArgs e)
    {
        if (study?.ActiveSubject is { } subject && Window.GetWindow(this)?.DataContext is MainViewModel shell)
            await shell.OpenBankAsync(subject.Id, study.Screen == StudyScreen.Topic ? study.ReadingTopic?.Id : practice?.Topic?.Id);
    }
}
