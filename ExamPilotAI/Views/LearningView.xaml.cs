using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using ExamPilotAI.Models;
using ExamPilotAI.Services.AI;
using ExamPilotAI.ViewModels;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Views;

public partial class LearningView : UserControl
{
    private LearningViewModel? observed;
    private bool follow = true;
    private long? displayedSession;

    public LearningView()
    {
        InitializeComponent();
        Loaded += (_, _) => Observe(DataContext as LearningViewModel);
        Unloaded += (_, _) => Observe(null);
        DataContextChanged += (_, _) => { if (IsLoaded) Observe(DataContext as LearningViewModel); };
    }

    private void Observe(LearningViewModel? learning)
    {
        if (observed is not null)
        {
            observed.PropertyChanged -= ModelChanged;
            observed.ConversationChanged -= ConversationChanged;
            observed.ConfirmWikipedia = null;
            observed.ConfirmHostedStudy = null;
        }
        observed = learning;
        if (observed is not null)
        {
            observed.PropertyChanged += ModelChanged;
            observed.ConversationChanged += ConversationChanged;
            observed.ConfirmWikipedia = () => MessageBox.Show(Window.GetWindow(this),
                "Allow Wikipedia Search for this session? Each time you send with Wikipedia Search selected, Wikipedia receives your question and IP address, even without AI. With AI connected, relevant excerpts accompany your question to the provider.",
                "Wikipedia Search", MessageBoxButton.YesNo, MessageBoxImage.Information, MessageBoxResult.No) == MessageBoxResult.Yes;
            observed.ConfirmHostedStudy = ConfirmHostedStudy;
            ResetFollowForSession();
        }
    }

    private bool ConfirmHostedStudy(AiSession session) =>
        MessageBox.Show(Window.GetWindow(this),
            $"Send study content to {session.Provider.Name} at {session.Endpoint}?\n\nThe destination may receive your current request and relevant excerpts from attached materials. Explicit follow-ups also send the selected response. Learning History stays local. Its data handling terms apply. Your current question may also include search excerpts you requested.",
            "Share study content with AI", MessageBoxButton.YesNo, MessageBoxImage.Information,
            MessageBoxResult.No) == MessageBoxResult.Yes;

    private void ModelChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(LearningViewModel.ActiveSession))
            ResetFollowForSession();
    }

    private void ResetFollowForSession()
    {
        var id = observed?.ActiveSession?.Id;
        if (id == displayedSession)
            return;
        displayedSession = id;
        follow = true;
        QueueScroll();
    }

    private void ConversationChanged(object? sender, EventArgs e) => QueueScroll();

    private void ChatScrollChanged(object sender, ScrollChangedEventArgs e)
    {
        if (e.ExtentHeightChange != 0)
            QueueScroll();
        else if (e.VerticalChange != 0)
            follow = ChatScroll.ScrollableHeight - ChatScroll.VerticalOffset <= 20;
    }

    private void QueueScroll()
    {
        if (follow)
            Dispatcher.InvokeAsync(() => { if (follow) ChatScroll.ScrollToEnd(); }, DispatcherPriority.Loaded);
    }

    private void Back(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is MainViewModel shell)
            shell.CloseLearningCommand.Execute(null);
    }

    private async void OpenQuestionBank(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this)?.DataContext is MainViewModel shell)
            await shell.OpenBankAsync();
    }

    private async void PractiseSavedSet(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: SavedLearningItem { Kind: LearningAction.Mcq } set } &&
            Window.GetWindow(this)?.DataContext is MainViewModel shell)
            await shell.PractiseSetAsync(set.Id);
    }

    private void FocusComposer(object sender, RoutedEventArgs e) => Composer.Focus();

    private void ComposerKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || (Keyboard.Modifiers & ModifierKeys.Shift) != 0)
            return;
        e.Handled = true;
        if (DataContext is LearningViewModel { CanSend: true } learning)
            learning.SendCommand.Execute(null);
    }

    private async void SelectSession(object sender, SelectionChangedEventArgs e)
    {
        if (sender is ComboBox { DataContext: LearningViewModel { CanEdit: true } learning, SelectedItem: LearningSession session })
            await learning.SelectSessionAsync(session);
    }

    private async void AttachFiles(object sender, RoutedEventArgs e)
    {
        if (DataContext is LearningViewModel { CanEdit: true } learning && StudyFilePicker.Browse(Window.GetWindow(this)) is { } files)
            await learning.AttachFilesAsync(files);
    }

    private async void ChooseMaterials(object sender, RoutedEventArgs e)
    {
        if (DataContext is not LearningViewModel { CanEdit: true } learning)
            return;
        try
        {
            var materials = await learning.GetMaterialsAsync();
            if (!learning.CanEdit || !IsVisible)
                return;
            if (materials.Count == 0)
            {
                learning.Status = "My Subjects has no imported materials yet.";
                return;
            }
            var picker = new LearningMaterialPicker(materials) { Owner = Window.GetWindow(this) };
            if (picker.ShowDialog() == true)
                await learning.AttachMaterialsAsync(picker.SelectedIds);
        }
        catch (Exception error) when (error is SqliteException or IOException or UnauthorizedAccessException)
        {
            learning.Status = "My Subjects could not be read. Check local storage and try again.";
        }
    }

    private async void ClearChat(object sender, RoutedEventArgs e)
    {
        if (DataContext is not LearningViewModel { CanEdit: true } learning)
            return;
        if (MessageBox.Show(Window.GetWindow(this), "Remove the messages in this conversation? Attachments, saved summaries, and question sets will be kept.",
                "Clear Chat", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
            await learning.ClearConfirmedAsync();
    }

    private void CopyResponse(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: LearningMessage { Body.Length: > 0 } message } ||
            DataContext is not LearningViewModel learning)
            return;
        try { Clipboard.SetText(message.Body); }
        catch (ExternalException) { learning.Status = "The clipboard is busy. Try copying again."; }
    }
}
