using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Models;

namespace ExamPilotAI.ViewModels;

public sealed partial class StudyViewModel
{
    [ObservableProperty] private StudyChapter? readingChapter;
    [ObservableProperty] private StudyTopic? readingTopic;
    [ObservableProperty] private IReadOnlyList<StudySourceText> topicContent = [];
    [ObservableProperty] private string noteDraft = "";
    [ObservableProperty] private int readingTab;
    [ObservableProperty] private bool showChapterContents = true;
    [ObservableProperty] private bool focusReading;
    private string savedNote = "";

    public bool CanReadPreviousTopic => TopicIndex() > 0;
    public bool CanReadNextTopic
    {
        get
        {
            var index = TopicIndex();
            return index >= 0 && index + 1 < Chapters.Sum(chapter => chapter.Topics.Count);
        }
    }
    public bool HasUnsavedNote => ReadingTopic is not null && NoteDraft != savedNote;
    public bool ContentsVisible => ShowChapterContents && !FocusReading;
    public string ContentsButtonLabel => ShowChapterContents ? "Hide Chapter Contents" : "Show Chapter Contents";
    public string FocusButtonLabel => FocusReading ? "Exit Focus Mode" : "Focus Reading Mode";

    [RelayCommand]
    private Task StudyChapterAsync(StudyChapter? chapter) => chapter?.Topics.FirstOrDefault() is { } first
        ? OpenTopicAsync(first, resetReader: true) : Task.CompletedTask;

    [RelayCommand]
    private Task StudyTopicAsync(StudyTopic? topic) => topic is null
        ? Task.CompletedTask : OpenTopicAsync(topic, resetReader: Screen != StudyScreen.Topic);

    [RelayCommand]
    private Task PreviousTopicAsync() => MoveTopicAsync(-1);

    [RelayCommand]
    private Task NextTopicAsync() => MoveTopicAsync(1);

    private Task MoveTopicAsync(int direction)
    {
        var topics = AllTopics();
        var current = TopicIndex();
        var next = current + direction;
        return current >= 0 && next >= 0 && next < topics.Count
            ? OpenTopicAsync(topics[next], resetReader: false) : Task.CompletedTask;
    }

    private Task OpenTopicAsync(StudyTopic topic, bool resetReader) => RunAsync(async () =>
    {
        var chapter = Chapters.FirstOrDefault(item => item.Topics.Any(candidate => candidate.Id == topic.Id));
        if (chapter is null)
            return;
        await PersistTopicNoteAsync();
        var (text, note) = await Task.Run(() => (storage.Repository.ReadTopic(topic.Id), storage.Repository.ReadTopicNote(topic.Id)));
        ReadingChapter = chapter;
        ReadingTopic = topic;
        TopicContent = text;
        savedNote = note;
        NoteDraft = note;
        if (resetReader)
        {
            ReadingTab = 0;
            ShowChapterContents = true;
            FocusReading = false;
        }
        Screen = StudyScreen.Topic;
        NotifyTopicActions();
    });

    [RelayCommand]
    private Task ReturnFromTopicAsync() => RunAsync(async () =>
    {
        await PersistTopicNoteAsync();
        ClearTopicReader();
        ShowWorkspace();
    });

    [RelayCommand]
    private Task SaveTopicNoteAsync() => RunAsync(async () =>
    {
        await PersistTopicNoteAsync();
        Status = "Note saved.";
    });

    public bool SaveTopicNoteBeforeClose()
    {
        if (!HasUnsavedNote)
            return true;
        try
        {
            storage.Repository.SaveTopicNote(ReadingTopic!.Id, NoteDraft);
            savedNote = NoteDraft;
            OnPropertyChanged(nameof(HasUnsavedNote));
            return true;
        }
        catch (Exception error) when (IsExpected(error))
        {
            Status = DisplayError(error);
            return false;
        }
    }

    private async Task PersistTopicNoteAsync()
    {
        if (!HasUnsavedNote || ReadingTopic is not { } topic)
            return;
        var text = NoteDraft;
        await Task.Run(() => storage.Repository.SaveTopicNote(topic.Id, text));
        savedNote = text;
        OnPropertyChanged(nameof(HasUnsavedNote));
    }

    [RelayCommand]
    private void ToggleChapterContents() => ShowChapterContents = !ShowChapterContents;

    [RelayCommand]
    private void ToggleFocusReading()
    {
        FocusReading = !FocusReading;
        if (FocusReading)
            ReadingTab = 0;
    }

    partial void OnNoteDraftChanged(string value) => OnPropertyChanged(nameof(HasUnsavedNote));

    partial void OnShowChapterContentsChanged(bool value)
    {
        OnPropertyChanged(nameof(ContentsVisible));
        OnPropertyChanged(nameof(ContentsButtonLabel));
    }

    partial void OnFocusReadingChanged(bool value)
    {
        OnPropertyChanged(nameof(ContentsVisible));
        OnPropertyChanged(nameof(FocusButtonLabel));
    }

    private List<StudyTopic> AllTopics() => Chapters.SelectMany(chapter => chapter.Topics).ToList();

    private int TopicIndex() => ReadingTopic is { } topic ? AllTopics().FindIndex(item => item.Id == topic.Id) : -1;

    private void ClearTopicReader()
    {
        ReadingTopic = null;
        ReadingChapter = null;
        TopicContent = [];
        savedNote = "";
        NoteDraft = "";
        FocusReading = false;
        NotifyTopicActions();
    }

    private void NotifyTopicActions()
    {
        OnPropertyChanged(nameof(CanReadPreviousTopic));
        OnPropertyChanged(nameof(CanReadNextTopic));
        OnPropertyChanged(nameof(HasUnsavedNote));
    }
}
