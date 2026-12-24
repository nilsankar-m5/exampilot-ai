using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.ViewModels;

public enum PracticeScreen { Bank, Attempt, Results, Report }

public sealed partial class PracticeCenterViewModel : ObservableObject
{
    public sealed record Option(int Index, string Label, bool Selected);
    public sealed record Jump(int Index, string Label, string State, bool Current, bool Bookmarked);

    private readonly StudyStorage storage;
    private readonly TimeProvider time;
    private readonly PracticeClock clock;
    private IReadOnlyList<BankQuestion> bank = [];
    private IReadOnlyList<ScoredAttempt> history = [];
    private IReadOnlyDictionary<long, (long? SubjectId, long? TopicId, string Label)> scopes =
        new Dictionary<long, (long?, long?, string)>();
    private IReadOnlySet<long> flagged = new HashSet<long>();
    private IReadOnlySet<long> bookmarks = new HashSet<long>();
    private bool active;
    private bool configuring;
    private int index;
    private PracticeScreen resultsBack;
    private IReadOnlyList<BankQuestion> queued = [];
    private string queuedLabel = "";

    [ObservableProperty] private PracticeScreen screen;
    [ObservableProperty] private bool busy;
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string search = "";
    [ObservableProperty] private bool bookmarkedOnly;
    [ObservableProperty] private string difficulty = "All difficulties";
    [ObservableProperty] private IReadOnlyList<BankQuestion> filtered = [];
    [ObservableProperty] private IReadOnlyList<PracticeScopeChoice> subjects = [];
    [ObservableProperty] private IReadOnlyList<PracticeScopeChoice> topics = [];
    [ObservableProperty] private IReadOnlyList<PracticeScopeChoice> sets = [];
    [ObservableProperty] private PracticeScopeChoice? selectedSubject;
    [ObservableProperty] private PracticeScopeChoice? selectedTopic;
    [ObservableProperty] private PracticeScopeChoice? selectedSet;
    [ObservableProperty] private ScoredAttempt? draft;
    [ObservableProperty] private ScoredAttempt? attempt;
    [ObservableProperty] private PracticeAnswer? question;
    [ObservableProperty] private PracticeAnswer? reviewAnswer;
    [ObservableProperty] private IReadOnlyList<Option> options = [];
    [ObservableProperty] private IReadOnlyList<Jump> navigator = [];
    [ObservableProperty] private bool confirmFinish;
    [ObservableProperty] private bool confirmReplace;
    [ObservableProperty] private IReadOnlyList<PracticeScopeChoice> reportSubjects = [];
    [ObservableProperty] private IReadOnlyList<PracticeScopeChoice> reportTopics = [];
    [ObservableProperty] private PracticeScopeChoice? reportSubject;
    [ObservableProperty] private PracticeScopeChoice? reportTopic;
    [ObservableProperty] private TopicPracticeSummary? selectedRecommendation;
    [ObservableProperty] private IReadOnlyList<TopicPracticeSummary> topicSummary = [];
    [ObservableProperty] private IReadOnlyList<SubjectPracticeSummary> subjectSummary = [];
    [ObservableProperty] private IReadOnlyList<PracticeHistoryRow> historyRows = [];
    [ObservableProperty] private IReadOnlyList<PracticeHistoryRow> trendRows = [];
    [ObservableProperty] private string reportTotals = "";
    [ObservableProperty] private string reportAccuracy = "";
    [ObservableProperty] private string reportTime = "";
    [ObservableProperty] private string recommendation = "";

    public PracticeCenterViewModel(StudyStorage storage, TimeProvider? time = null)
    {
        this.storage = storage;
        this.time = time ?? TimeProvider.System;
        clock = new(this.time);
    }

    public IReadOnlyList<string> Difficulties { get; } = ["All difficulties", "Easy", "Medium", "Hard"];
    public bool HasDraft => Draft is not null;
    public bool HasBankItems => Filtered.Count > 0;
    public bool CanStart => Filtered.Any(question => question.CanPractise);
    public bool CanPrevious => index > 0;
    public bool CanNext => Attempt is not null && index + 1 < Attempt.Answers.Count;
    public bool CanClear => Question?.SelectedIndex is not null;
    public bool IsBookmarked => Question?.QuestionId is long id && bookmarks.Contains(id);
    public bool CanBookmark => Question?.QuestionId is not null;
    public bool HasReviewAnswer => ReviewAnswer is not null;
    public bool CanOpenReviewTopic => ReviewScope is { SubjectId: not null, TopicId: not null };
    internal (long? SubjectId, long? TopicId, string Label) ReviewScope =>
        ReviewAnswer?.TopicScopeId is long id ? scopes.GetValueOrDefault(id) : default;
    public string BookmarkLabel => IsBookmarked ? "Remove Bookmark" : "Bookmark";
    public string Position => Attempt is { } attempt ? $"Question {index + 1} of {attempt.Answers.Count}" : "";
    public string Progress => Attempt is { } attempt ? $"{attempt.Score.Answered} answered" : "";
    public string FinishText => $"Save this attempt? {Attempt?.Score.Unanswered ?? 0} unanswered question(s) will earn zero points.";
    public string ResultDetail => Attempt is { } attempt
        ? $"{attempt.Score.Incorrect} incorrect · {attempt.Score.Unanswered} unanswered · {attempt.Score.AccuracyLabel} · {attempt.ElapsedLabel}" : "";
    public bool CanRevisitTopic => SelectedRecommendation is { LiveSubjectId: not null, LiveTopicId: not null };
    public bool HasHistory => HistoryRows.Count > 0;
    public bool HasTopics => TopicSummary.Count > 0;
    public bool HasSubjectScores => SubjectSummary.Count > 0;
    public long? RevisitSubject => SelectedRecommendation?.LiveSubjectId;
    public long? RevisitTopic => SelectedRecommendation?.LiveTopicId;

    internal Task OpenBankAsync(long? subject = null, long? topic = null, long? set = null) => RunAsync(() => LoadBankAsync(subject, topic, set));

    private async Task LoadBankAsync(long? subject = null, long? topic = null, long? set = null)
    {
        SetActive(false);
        Screen = PracticeScreen.Bank;
        ConfirmReplace = false;
        var data = await Task.Run(() => (storage.QuestionBank.List(), storage.ScoredPractice.Draft(), storage.QuestionBank.BookmarkIds()));
        bank = data.Item1;
        Draft = data.Item2;
        bookmarks = data.Item3;
        configuring = true;
        Search = "";
        Difficulty = Difficulties[0];
        BookmarkedOnly = false;
        Subjects = [new(null, "All subjects"), .. bank.Where(q => q.SubjectId.HasValue).DistinctBy(q => q.SubjectId)
            .OrderBy(q => q.SubjectLabel).Select(q => new PracticeScopeChoice(q.SubjectId, q.SubjectLabel)), new(0, "Unassigned source")];
        Sets = [new(null, "All sets"), .. bank.DistinctBy(q => q.SetId).Select(q => new PracticeScopeChoice(q.SetId, $"Set {q.SetId}"))];
        SelectedSubject = Subjects.FirstOrDefault(choice => choice.Id == subject) ?? Subjects[0];
        SelectedSet = Sets.FirstOrDefault(choice => choice.Id == set) ?? Sets[0];
        SetBankTopics(topic);
        configuring = false;
        FilterBank();
    }

    internal Task PractiseSetAsync(long set) => RunAsync(async () =>
    {
        await LoadBankAsync(set: set);
        await StartSelectionAsync();
    });

    [RelayCommand]
    private Task StartAsync() => RunAsync(StartSelectionAsync);

    private async Task StartSelectionAsync()
    {
        queued = Filtered.Where(item => item.CanPractise).Take(30).ToArray();
        if (queued.Count == 0)
        {
            Status = "No available questions match this selection.";
            return;
        }
        if (Filtered.Count(item => item.CanPractise) > 30)
            Status = "Starting with the first 30 matching questions.";
        queuedLabel = SelectedSet?.Id.HasValue == true ? SelectedSet.Label
            : SelectedTopic?.Id is > 0 ? SelectedTopic.Label : SelectedSubject?.Id is > 0 ? SelectedSubject.Label : "Question Bank";
        if (Draft is not null)
        {
            ConfirmReplace = true;
            return;
        }
        await StartQueuedAsync();
    }

    [RelayCommand]
    private Task ReplaceAsync() => RunAsync(async () =>
    {
        if (!ConfirmReplace || Draft is not { } draft)
            return;
        await Task.Run(() => storage.ScoredPractice.Abandon(draft.Id));
        Draft = null;
        await StartQueuedAsync();
    });

    [RelayCommand]
    private void CancelReplace() => ConfirmReplace = false;

    private async Task StartQueuedAsync()
    {
        ConfirmReplace = false;
        var started = time.GetUtcNow();
        Begin(await Task.Run(() => storage.ScoredPractice.Start(queuedLabel, queued, started)));
    }

    [RelayCommand]
    private Task ResumeAsync() => RunAsync(async () =>
    {
        if (await Task.Run(() => storage.ScoredPractice.Draft()) is { } draft)
            Begin(draft);
    });

    private void Begin(ScoredAttempt attempt)
    {
        Draft = attempt;
        Attempt = attempt;
        ConfirmReplace = false;
        ConfirmFinish = false;
        clock.Reset(attempt.ElapsedMilliseconds);
        Screen = PracticeScreen.Attempt;
        var first = attempt.Answers.ToList().FindIndex(answer => answer.SelectedIndex is null);
        ShowQuestion(Math.Max(0, first));
        if (active)
            clock.Resume();
    }

    [RelayCommand]
    private void Previous()
    {
        if (CanPrevious)
            ShowQuestion(index - 1);
    }

    [RelayCommand]
    private void Next()
    {
        if (CanNext)
            ShowQuestion(index + 1);
    }

    [RelayCommand]
    private void JumpTo(int position) => ShowQuestion(position);

    [RelayCommand]
    private Task ChooseAsync(int selected) => SaveAnswerAsync(selected);

    [RelayCommand]
    private Task ClearAsync() => SaveAnswerAsync(null);

    private Task SaveAnswerAsync(int? selected) => RunAsync(async () =>
    {
        if (Screen != PracticeScreen.Attempt || Attempt is not { State: "draft" } attempt || Question is not { } question)
            return;
        var elapsed = clock.ElapsedMilliseconds;
        await Task.Run(() => storage.ScoredPractice.SelectAnswer(attempt.Id, question.Position, selected, elapsed));
        Attempt = attempt with { Answers = attempt.Answers.Select(answer =>
            answer.Position == question.Position ? answer with { SelectedIndex = selected } : answer).ToArray() };
        ShowQuestion(index);
    });

    [RelayCommand]
    private Task BookmarkQuestionAsync(BankQuestion? question) => ToggleBookmarkAsync(question?.Id);

    [RelayCommand]
    private Task BookmarkCurrentAsync() => ToggleBookmarkAsync(Question?.QuestionId);

    private Task ToggleBookmarkAsync(long? questionId) => RunAsync(async () =>
    {
        if (questionId is not long id)
            return;
        var marked = await Task.Run(() => storage.QuestionBank.ToggleBookmark(id));
        bookmarks = marked ? bookmarks.Append(id).ToHashSet() : bookmarks.Where(value => value != id).ToHashSet();
        bank = bank.Select(question => question.Id == id ? question with { Bookmarked = marked } : question).ToArray();
        FilterBank();
        if (Screen == PracticeScreen.Attempt)
            ShowQuestion(index);
    });

    [RelayCommand]
    private void AskFinish() => ConfirmFinish = true;

    [RelayCommand]
    private void CancelFinish() => ConfirmFinish = false;

    [RelayCommand]
    private Task FinishAsync() => RunAsync(async () =>
    {
        if (!ConfirmFinish || Attempt is not { } attempt)
            return;
        clock.Pause();
        var elapsed = clock.ElapsedMilliseconds;
        var finished = time.GetUtcNow();
        try
        {
            var completed = await Task.Run(() => storage.ScoredPractice.Finish(attempt.Id, finished, elapsed));
            Draft = null;
            await ShowResultsAsync(completed, PracticeScreen.Bank);
        }
        finally
        {
            if (active && Screen == PracticeScreen.Attempt)
                clock.Resume();
        }
    });

    [RelayCommand]
    private Task OpenResultAsync(PracticeHistoryRow? row) => RunAsync(async () =>
    {
        if (row is not null && await Task.Run(() => storage.ScoredPractice.Read(row.Attempt.Id)) is { State: "complete" } attempt)
            await ShowResultsAsync(attempt, PracticeScreen.Report);
    });

    [RelayCommand]
    private Task ResultsBackAsync() => resultsBack == PracticeScreen.Report ? OpenReportAsync() : OpenBankAsync();

    [RelayCommand]
    private Task RetakeAsync() => RunAsync(async () =>
    {
        if (Attempt is not { State: "complete" } old)
            return;
        var ids = old.Answers.Select(answer => answer.QuestionId).ToArray();
        var current = (await Task.Run(storage.QuestionBank.List)).ToDictionary(question => question.Id);
        queued = ids.Where(id => id.HasValue && current.TryGetValue(id.Value, out var item) && item.CanPractise)
            .Select(id => current[id!.Value]).ToArray();
        if (queued.Count != old.Answers.Count)
        {
            Status = "Some questions are unavailable for a retake. Choose a selection from the question bank.";
            return;
        }
        queuedLabel = old.Label;
        Draft = await Task.Run(storage.ScoredPractice.Draft);
        if (Draft is not null)
        {
            ConfirmReplace = true;
            return;
        }
        await StartQueuedAsync();
    });

    private async Task ShowResultsAsync(ScoredAttempt attempt, PracticeScreen back)
    {
        scopes = await Task.Run(storage.ScoredPractice.Scopes);
        ConfirmFinish = false;
        Attempt = attempt;
        ReviewAnswer = attempt.Answers.FirstOrDefault();
        resultsBack = back;
        Screen = PracticeScreen.Results;
        OnPropertyChanged(nameof(ResultDetail));
    }

    internal Task OpenReportAsync() => RunAsync(async () =>
    {
        SetActive(false);
        Screen = PracticeScreen.Report;
        var data = await Task.Run(() => (storage.ScoredPractice.History(), storage.ScoredPractice.Scopes(),
            storage.ScoredPractice.FlaggedQuestions(), storage.QuestionBank.BookmarkIds()));
        history = data.Item1;
        scopes = data.Item2;
        flagged = data.Item3;
        bookmarks = data.Item4;
        configuring = true;
        ReportSubjects = [new(null, "All subjects"), .. history.SelectMany(attempt => attempt.Answers)
            .Where(answer => answer.SubjectScopeId.HasValue).DistinctBy(answer => answer.SubjectScopeId)
            .Select(answer => new PracticeScopeChoice(answer.SubjectScopeId, scopes.GetValueOrDefault(answer.SubjectScopeId!.Value).Label ?? answer.SubjectLabel))
            .OrderBy(choice => choice.Label), new(0, "Unassigned source")];
        ReportSubject = ReportSubjects[0];
        SetReportTopics();
        configuring = false;
        FilterReport();
    });

    internal void SetActive(bool value)
    {
        active = value;
        if (Screen != PracticeScreen.Attempt || Attempt is not { State: "draft" })
            return;
        if (value)
            clock.Resume();
        else
        {
            clock.Pause();
            Checkpoint();
        }
    }

    internal void Checkpoint()
    {
        if (Screen != PracticeScreen.Attempt || Attempt is not { State: "draft" } attempt || Busy)
            return;
        try { storage.ScoredPractice.Checkpoint(attempt.Id, clock.ElapsedMilliseconds); }
        catch (Exception error) when (StorageError(error)) { Status = "Practice time could not be saved. The app will try again."; }
    }

    partial void OnDraftChanged(ScoredAttempt? value) => OnPropertyChanged(nameof(HasDraft));
    partial void OnReviewAnswerChanged(PracticeAnswer? value)
    {
        OnPropertyChanged(nameof(HasReviewAnswer));
        OnPropertyChanged(nameof(CanOpenReviewTopic));
    }
    partial void OnSearchChanged(string value) => FilterBank();
    partial void OnDifficultyChanged(string value) => FilterBank();
    partial void OnBookmarkedOnlyChanged(bool value) => FilterBank();
    partial void OnSelectedSetChanged(PracticeScopeChoice? value) => FilterBank();
    partial void OnSelectedTopicChanged(PracticeScopeChoice? value) => FilterBank();
    partial void OnSelectedSubjectChanged(PracticeScopeChoice? value)
    {
        if (configuring)
            return;
        SetBankTopics(null);
        FilterBank();
    }

    private void SetBankTopics(long? preferred)
    {
        Topics = [new(null, "All topics"), .. bank.Where(q => q.TopicId.HasValue &&
            (SelectedSubject?.Id is not long id || q.SubjectId == id)).DistinctBy(q => q.TopicId)
            .OrderBy(q => q.TopicLabel).Select(q => new PracticeScopeChoice(q.TopicId, q.TopicLabel)), new(0, "Unmapped topic")];
        SelectedTopic = Topics.FirstOrDefault(choice => choice.Id == preferred) ?? Topics[0];
    }

    private void FilterBank()
    {
        if (configuring)
            return;
        var search = Search.Trim();
        Filtered = bank.Where(q =>
            (SelectedSubject?.Id is not long subject || (q.SubjectId ?? 0) == subject) &&
            (SelectedTopic?.Id is not long topic || (q.TopicId ?? 0) == topic) &&
            (SelectedSet?.Id is not long set || q.SetId == set) &&
            (Difficulty == Difficulties[0] || q.Difficulty == Difficulty) &&
            (!BookmarkedOnly || q.Bookmarked) &&
            (search.Length == 0 || q.Prompt.Contains(search, StringComparison.OrdinalIgnoreCase) ||
                q.TopicLabel.Contains(search, StringComparison.OrdinalIgnoreCase) || q.Filename.Contains(search, StringComparison.OrdinalIgnoreCase))).ToArray();
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(HasBankItems));
    }

    private void ShowQuestion(int position)
    {
        if (Attempt is not { } attempt || position < 0 || position >= attempt.Answers.Count)
            return;
        index = position;
        Question = attempt.Answers[position];
        Options = Question.Options.Select((text, i) => new Option(i, $"{(char)('A' + i)}. {text}", Question.SelectedIndex == i)).ToArray();
        Navigator = attempt.Answers.Select(item =>
        {
            var bookmarked = item.QuestionId is long id && bookmarks.Contains(id);
            var state = $"Question {item.Position + 1}, {(item.SelectedIndex.HasValue ? "answered" : "unanswered")}" +
                (item.Position == index ? ", current" : "") + (bookmarked ? ", bookmarked" : "");
            return new Jump(item.Position, $"{item.Position + 1}{(item.SelectedIndex.HasValue ? " ✓" : "")}{(bookmarked ? " ★" : "")}",
                state, item.Position == index, bookmarked);
        }).ToArray();
        foreach (var property in new[] { nameof(CanPrevious), nameof(CanNext), nameof(CanClear), nameof(CanBookmark),
                     nameof(BookmarkLabel), nameof(Position), nameof(Progress), nameof(FinishText) })
            OnPropertyChanged(property);
    }

    partial void OnReportSubjectChanged(PracticeScopeChoice? value)
    {
        if (configuring)
            return;
        SetReportTopics();
        FilterReport();
    }

    partial void OnReportTopicChanged(PracticeScopeChoice? value) => FilterReport();

    private void SetReportTopics()
    {
        ReportTopics = [new(null, "All topics"), .. history.SelectMany(attempt => attempt.Answers)
            .Where(answer => answer.TopicScopeId.HasValue && (ReportSubject?.Id is not long subject || (answer.SubjectScopeId ?? 0) == subject))
            .DistinctBy(answer => answer.TopicScopeId)
            .Select(answer => new PracticeScopeChoice(answer.TopicScopeId, scopes.GetValueOrDefault(answer.TopicScopeId!.Value).Label ?? answer.TopicLabel))
            .OrderBy(choice => choice.Label), new(0, "Unmapped topic")];
        ReportTopic = ReportTopics[0];
    }

    private void FilterReport()
    {
        if (configuring)
            return;
        var data = PracticeReport.Create(history, scopes, flagged, ReportSubject?.Id, ReportTopic?.Id, bookmarks.Count);
        HistoryRows = data.History;
        TrendRows = data.History.Take(8).Reverse().ToArray();
        SubjectSummary = data.Subjects;
        TopicSummary = data.Topics;
        SelectedRecommendation = data.Topics.FirstOrDefault(topic => topic.Assessment == "Revisit") ?? data.Topics.FirstOrDefault();
        ReportTotals = $"{data.History.Count} completed · {data.Score.Answered} answered · {data.Bookmarks} bookmarks in your bank";
        ReportAccuracy = $"{data.Score.Correct} correct · {data.Score.Incorrect} incorrect · {data.Score.Unanswered} unanswered · {data.Score.AccuracyLabel}";
        ReportTime = data.ElapsedMilliseconds is long elapsed ? $"{ScoredAttempt.FormatElapsed(elapsed)} total practice time"
            : "Elapsed time is shown per attempt.";
        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(HasTopics));
        OnPropertyChanged(nameof(HasSubjectScores));
    }

    partial void OnSelectedRecommendationChanged(TopicPracticeSummary? value)
    {
        Recommendation = value?.Assessment switch
        {
            "Revisit" => $"Revisit {value.Label} in your study material, then practise its saved questions again.",
            "Strong" => $"{value.Label} is a strength in your recent answers. Try another topic or revisit your bookmarks.",
            "Keep practising" => $"Review any missed questions in {value.Label} and try another set.",
            _ => "Answer at least five distinct questions across two attempts in a topic to see a stronger recommendation."
        };
        OnPropertyChanged(nameof(CanRevisitTopic));
    }

    private async Task RunAsync(Func<Task> action)
    {
        if (Busy)
            return;
        Busy = true;
        Status = "";
        try { await action(); }
        catch (InvalidOperationException error) { Status = error.Message; }
        catch (Exception error) when (StorageError(error)) { Status = "Practice data could not be accessed. Check local storage and try again."; }
        finally
        {
            Busy = false;
            if (!active)
                Checkpoint();
        }
    }

    private static bool StorageError(Exception error) => error is IOException or UnauthorizedAccessException or SqliteException;
}
