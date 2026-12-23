using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.ViewModels;

public sealed partial class OfflinePracticeViewModel(StudyStorage storage, Func<Func<Task>, Task> runStudyOperation) : ObservableObject
{
    public sealed record Choice(long? Id, string Label);
    private Subject? subject;
    private IReadOnlyList<StudyChapter> outline = [];
    private IReadOnlyList<OfflinePracticeItem> items = [];
    private int index;
    private int selectionVersion;
    private bool configuring;
    private OfflinePracticeItem? editing;

    [ObservableProperty] private IReadOnlyList<Choice> chapterChoices = [];
    [ObservableProperty] private IReadOnlyList<Choice> topicChoices = [];
    [ObservableProperty] private Choice? chapter;
    [ObservableProperty] private Choice? topic;
    [ObservableProperty] private int modeIndex;
    [ObservableProperty] private bool fixedTopic;
    [ObservableProperty] private bool busy;
    [ObservableProperty] private bool loading;
    [ObservableProperty] private OfflinePracticeItem? current;
    [ObservableProperty] private bool revealed;
    [ObservableProperty] private string response = "";
    [ObservableProperty] private string feedback = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private bool showEditor;
    [ObservableProperty] private IReadOnlyList<PracticePassage> sourceChoices = [];
    [ObservableProperty] private PracticePassage? editorSource;
    [ObservableProperty] private string editorPrompt = "";
    [ObservableProperty] private string editorAnswer = "";
    [ObservableProperty] private string editorExcerpt = "";

    public OfflinePracticeMode Mode => ModeIndex is >= 0 and <= 2 ? (OfflinePracticeMode)ModeIndex : OfflinePracticeMode.Flashcard;
    public string ModeHint => Mode switch
    {
        OfflinePracticeMode.Cloze => "Type the missing term, then check it against the source.",
        OfflinePracticeMode.QuestionAnswer => "Recall or write an answer, then reveal the source answer and assess your recall.",
        _ => "Recall the definition, then reveal the source answer."
    };
    public string ScopeLabel => FixedTopic ? Topic?.Label ?? "" : "";
    public bool HasCurrent => Current is not null;
    public bool CanCreate => Chapter?.Id is not null;
    public bool CanPrevious => index > 0;
    public bool CanNext => index + 1 < items.Count;
    public bool CanReview => Revealed && Current is { Reviewed: false };
    public bool CanChooseSource => editing is null;
    public bool IsCloze => Mode == OfflinePracticeMode.Cloze;
    public bool IsQuestionAnswer => Mode == OfflinePracticeMode.QuestionAnswer;
    public string Position => HasCurrent ? $"Question {index + 1} of {items.Count}" : "";
    public string EmptyMessage => CanCreate
        ? "There isn’t enough clear source material for questions in this mode. Try a different mode or topic."
        : "There are no saved questions in this mode. Choose a chapter or topic to start practising.";
    public string EditorTitle => editing is null ? "Add Practice Item" : "Edit Practice Item";
    public string EditorHint => IsCloze ? "Use ____ for one blank. The completed sentence must appear in the excerpt."
        : "Use an answer from the supporting excerpt.";

    internal Task SelectionLoad { get; private set; } = Task.CompletedTask;

    internal Task OpenAsync(Subject selectedSubject, IReadOnlyList<StudyChapter> chapters, StudyChapter? selectedChapter, StudyTopic? selectedTopic)
    {
        subject = selectedSubject;
        outline = chapters;
        configuring = true;
        FixedTopic = selectedTopic is not null;
        ChapterChoices = [new(null, "All saved items"), .. chapters.Select(value => new Choice(value.Id, value.Heading))];
        Chapter = ChapterChoices.FirstOrDefault(value => value.Id == selectedChapter?.Id && value.Id.HasValue)
            ?? ChapterChoices.ElementAtOrDefault(1) ?? ChapterChoices[0];
        SetTopics(selectedTopic?.Id);
        configuring = false;
        OnPropertyChanged(nameof(ScopeLabel));
        NotifyScope();
        return QueueSelectionLoad();
    }

    partial void OnChapterChanged(Choice? value)
    {
        if (configuring)
            return;
        configuring = true;
        SetTopics();
        configuring = false;
        NotifyScope();
        QueueSelectionLoad();
    }

    partial void OnTopicChanged(Choice? value)
    {
        if (!configuring)
            QueueSelectionLoad();
    }

    partial void OnModeIndexChanged(int value)
    {
        OnPropertyChanged(nameof(ModeHint));
        OnPropertyChanged(nameof(IsCloze));
        OnPropertyChanged(nameof(IsQuestionAnswer));
        OnPropertyChanged(nameof(EditorHint));
        if (!configuring && value >= 0)
            QueueSelectionLoad();
    }

    partial void OnRevealedChanged(bool value) => OnPropertyChanged(nameof(CanReview));

    private void SetTopics(long? selectedId = null)
    {
        var topics = outline.FirstOrDefault(value => value.Id == Chapter?.Id)?.Topics ?? [];
        TopicChoices = [new(null, "Whole chapter"), .. topics.Select(value => new Choice(value.Id, value.Heading))];
        Topic = TopicChoices.FirstOrDefault(value => value.Id == selectedId) ?? TopicChoices[0];
    }

    private PracticeScope? Scope => subject is { } selected && Chapter?.Id is long id ? new(selected.Id, id, Topic?.Id) : null;

    private void NotifyScope()
    {
        OnPropertyChanged(nameof(CanCreate));
        OnPropertyChanged(nameof(EmptyMessage));
    }

    private Task QueueSelectionLoad()
    {
        if (subject is null)
            return Task.CompletedTask;
        var request = ++selectionVersion;
        CancelEditor();
        SetCurrent([], 0);
        Loading = true;
        return SelectionLoad = LoadSelectionAsync(SelectionLoad, request);
    }

    private async Task LoadSelectionAsync(Task previous, int request)
    {
        await previous;
        if (request != selectionVersion)
            return;
        try
        {
            await runStudyOperation(() => RefreshAsync(generateWhenEmpty: true, request: request));
        }
        finally
        {
            if (request == selectionVersion)
                Loading = false;
        }
    }

    private async Task RefreshAsync(long? keepId = null, bool generateWhenEmpty = false, int? request = null)
    {
        CancelEditor();
        Status = "";
        if (subject is not { } selected)
            return;
        var chapterId = Chapter?.Id;
        var topicId = Topic?.Id;
        var mode = Mode;
        try
        {
            var result = await Task.Run(() => generateWhenEmpty
                ? storage.Practice.LoadOrGenerate(selected.Id, chapterId, topicId, mode)
                : storage.Practice.List(selected.Id, chapterId, topicId, mode));
            if (request is null || request == selectionVersion)
                SetCurrent(result, keepId is long id ? Math.Max(0, result.ToList().FindIndex(item => item.Id == id)) : 0);
        }
        catch (Exception error) when (IsStorageError(error) || error is InvalidOperationException)
        {
            if (request is null || request == selectionVersion)
                Status = error is InvalidOperationException ? "This selection is no longer available. Choose another topic."
                    : "Practice could not be loaded. Check storage and try again.";
        }
    }

    [RelayCommand]
    private Task BeginAddAsync() => RunAsync(async () =>
    {
        if (Scope is not { } scope)
            return;
        var sources = await Task.Run(() => storage.Practice.Sources(scope));
        if (sources.Count == 0)
        {
            Status = "Choose a topic or chapter with linked source text.";
            return;
        }
        OpenEditor(null);
        SourceChoices = sources;
        EditorSource = sources[0];
    });

    [RelayCommand]
    private void BeginEdit()
    {
        if (Current is { } item)
            OpenEditor(item);
    }

    private void OpenEditor(OfflinePracticeItem? item)
    {
        editing = item;
        EditorPrompt = item?.Prompt ?? "";
        EditorAnswer = item?.Answer ?? "";
        EditorExcerpt = item?.Excerpt ?? "";
        ShowEditor = true;
        OnPropertyChanged(nameof(EditorTitle));
        OnPropertyChanged(nameof(CanChooseSource));
    }

    [RelayCommand]
    private Task SaveEditorAsync() => RunAsync(async () =>
    {
        if (subject is not { } selected)
            return;
        var prompt = EditorPrompt;
        var answer = EditorAnswer;
        var item = editing;
        if (item is not null)
            await Task.Run(() => storage.Practice.Edit(selected.Id, item, prompt, answer));
        else if (Scope is { } scope && EditorSource is { } source)
        {
            var draft = new PracticeDraft(Mode, prompt, answer, source, EditorExcerpt);
            await Task.Run(() => storage.Practice.Add(scope, draft));
        }
        else
            return;
        await RefreshAsync(item?.Id);
    });

    [RelayCommand]
    private void CancelEditor()
    {
        ShowEditor = false;
        EditorSource = null;
        SourceChoices = [];
        editing = null;
    }

    [RelayCommand]
    private Task MarkReviewedAsync() => RunAsync(async () =>
    {
        if (!CanReview || subject is not { } selected || Current is not { } item)
            return;
        await Task.Run(() => storage.Practice.Review(selected.Id, item.Id));
        var updated = item with { Reviewed = true };
        items = items.Select(question => question.Id == item.Id ? updated : question).ToArray();
        Current = updated;
        OnPropertyChanged(nameof(CanReview));
    });

    internal Task DeleteAsync(OfflinePracticeItem item) => RunAsync(async () =>
    {
        if (subject is not { } selected)
            return;
        await Task.Run(() => storage.Practice.Delete(selected.Id, item.Id));
        await RefreshAsync();
    });

    [RelayCommand]
    private void Previous()
    {
        if (CanPrevious)
            SetCurrent(items, index - 1);
    }

    [RelayCommand]
    private void Next()
    {
        if (CanNext)
            SetCurrent(items, index + 1);
    }

    [RelayCommand]
    private void Reveal() => Revealed = HasCurrent;

    [RelayCommand]
    private void CheckAnswer()
    {
        if (!IsCloze || Current is not { } item)
            return;
        Feedback = string.IsNullOrWhiteSpace(Response) ? "Enter an answer first."
            : OfflinePracticeGenerator.IsCorrect(item.Answer, Response)
                ? "Matches the source answer." : "Does not match the source answer. Try again or reveal it.";
    }

    [RelayCommand]
    private void SelfCheck(string? result)
    {
        if (IsQuestionAnswer && Revealed)
            Feedback = result == "recalled" ? "Self-check: recalled." : "Self-check: needs more practice.";
    }

    private void SetCurrent(IReadOnlyList<OfflinePracticeItem> list, int position)
    {
        items = list;
        index = position;
        Revealed = false;
        Response = "";
        Current = list.ElementAtOrDefault(position);
        Feedback = "";
        Status = "";
        OnPropertyChanged(nameof(HasCurrent));
        OnPropertyChanged(nameof(CanPrevious));
        OnPropertyChanged(nameof(CanNext));
        OnPropertyChanged(nameof(CanReview));
        OnPropertyChanged(nameof(Position));
    }

    private async Task RunAsync(Func<Task> work)
    {
        if (Busy)
            return;
        Busy = true;
        Status = "";
        try { await runStudyOperation(work); }
        catch (Exception error) when (IsStorageError(error) || error is ArgumentException or InvalidOperationException)
        {
            Status = error is ArgumentException or InvalidOperationException ? error.Message
                : "Practice could not be saved. Check storage and try again.";
        }
        finally { Busy = false; }
    }

    private static bool IsStorageError(Exception error) => error is IOException or UnauthorizedAccessException or SqliteException;
}
