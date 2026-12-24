using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.ViewModels;

public sealed partial class LearningViewModel : ObservableObject
{
    private readonly StudyStorage storage;
    private readonly AiConnectionViewModel ai;
    private readonly StudyViewModel study;
    private readonly HostedStudyConsent hostedConsent = new();
    private CancellationTokenSource? generation;
    private long? mcqContextMessageId;

    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private bool isGenerating;
    [ObservableProperty] private bool showMcqSettings;
    [ObservableProperty] private bool showSaved;
    [ObservableProperty] private string input = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private string questionTopic = "";
    [ObservableProperty] private int questionCount = 10;
    [ObservableProperty] private QuestionDifficulty difficulty = QuestionDifficulty.Mixed;
    [ObservableProperty] private IReadOnlyList<LearningSession> sessions = [];
    [ObservableProperty] private LearningSession? activeSession;
    [ObservableProperty] private IReadOnlyList<LearningAttachment> attachments = [];
    [ObservableProperty] private IReadOnlyList<SavedLearningItem> savedItems = [];
    [ObservableProperty] private SavedSummary? selectedSummary;
    [ObservableProperty] private IReadOnlyList<SavedQuestion> selectedQuestions = [];

    public LearningViewModel(StudyStorage storage, AiConnectionViewModel ai, StudyViewModel study)
    {
        this.storage = storage;
        this.ai = ai;
        this.study = study;
        System.ComponentModel.PropertyChangedEventManager.AddHandler(ai, OnProviderChanged, string.Empty);
        study.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(StudyViewModel.IsBusy)) UpdateActions();
        };
        study.LearningIsBusy = () => IsBusy;
    }

    private void OnProviderChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs args)
        {
            if (args.PropertyName is nameof(AiConnectionViewModel.SelectedProvider) or nameof(AiConnectionViewModel.Endpoint))
                hostedConsent.Reset();
            if (args.PropertyName == nameof(AiConnectionViewModel.IsConnected))
            {
                OnPropertyChanged(nameof(ConnectionLabel));
                OnPropertyChanged(nameof(CanGenerate));
        OnPropertyChanged(nameof(CanSend));
            }
    }

    public ObservableCollection<LearningMessage> Messages { get; } = [];
    public IReadOnlyList<int> Counts => McqValidator.Counts;
    public IReadOnlyList<QuestionDifficulty> Difficulties { get; } = Enum.GetValues<QuestionDifficulty>();
    public bool CanEdit => !IsBusy && !study.IsBusy;
    public bool CanGenerate => CanEdit && ai.IsConnected;
    public string ConnectionLabel => ai.IsConnected ? ai.ConnectedDetails : "Offline · saved learning available";
    internal Func<AiSession, bool>? ConfirmHostedStudy { get; set; }

    public event EventHandler? ConversationChanged;

    partial void OnIsBusyChanged(bool value) => UpdateActions();

    private void UpdateActions()
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanGenerate));
        OnPropertyChanged(nameof(CanSend));
    }

    public Task OpenAsync() => RunLocalAsync(async repository =>
    {
        Sessions = await Task.Run(repository.Sessions);
        var selected = ActiveSession ?? Sessions.FirstOrDefault();
        if (selected is null)
        {
            var id = await Task.Run(repository.CreateSession);
            Sessions = await Task.Run(repository.Sessions);
            selected = Sessions.Single(item => item.Id == id);
        }
        await LoadSessionAsync(repository, selected);
    });

    [RelayCommand]
    private Task NewChatAsync() => RunLocalAsync(async repository =>
    {
        var id = await Task.Run(repository.CreateSession);
        Sessions = await Task.Run(repository.Sessions);
        Input = "";
        await LoadSessionAsync(repository, Sessions.Single(item => item.Id == id));
    });

    public Task SelectSessionAsync(LearningSession session) =>
        session.Id == ActiveSession?.Id ? Task.CompletedTask : RunLocalAsync(repository => LoadSessionAsync(repository, session));

    private async Task LoadSessionAsync(LearningRepository repository, LearningSession session)
    {
        var data = await Task.Run(() => (repository.Attachments(session.Id), repository.Messages(session.Id)));
        SearchMode = 0;
        ActiveSession = session;
        Attachments = data.Item1;
        Messages.Clear();
        foreach (var message in data.Item2)
            Messages.Add(message);
        ShowMcqSettings = false;
        ShowSaved = false;
        ConversationChanged?.Invoke(this, EventArgs.Empty);
    }

    public Task<IReadOnlyList<MaterialChoice>> GetMaterialsAsync() => Task.Run(() => storage.Learning.SubjectMaterials());

    public Task AttachMaterialsAsync(long[] ids) => RunLocalAsync(async repository =>
    {
        if (ActiveSession is not { } session)
            return;
        await Task.Run(() => repository.AttachMaterials(session.Id, ids));
        Attachments = await Task.Run(() => repository.Attachments(session.Id));
    });

    public Task AttachFilesAsync(string[] files) => RunLocalAsync(async repository =>
    {
        if (ActiveSession is not { } session)
            return;
        var failed = new List<string>();
        foreach (var path in files)
        {
            Status = $"Attaching {Path.GetFileName(path)}…";
            try
            {
                await Task.Run(async () => repository.AttachDocument(session.Id, await DocumentImporter.FromFileAsync(path)));
            }
            catch (Exception error) when (IsExpected(error))
            {
                if (failed.Count < 5)
                    failed.Add($"{Path.GetFileName(path)}: {ErrorText(error)}");
            }
        }
        Attachments = await Task.Run(() => repository.Attachments(session.Id));
        Status = failed.Count == 0 ? "" : string.Join(Environment.NewLine, failed);
    });

    [RelayCommand]
    private Task RemoveAttachmentAsync(LearningAttachment? attachment) => attachment is null ? Task.CompletedTask
        : RunLocalAsync(async repository =>
        {
            if (ActiveSession is not { } session)
                return;
            await Task.Run(() => repository.Detach(session.Id, attachment.Id));
            Attachments = await Task.Run(() => repository.Attachments(session.Id));
        });

    public Task ClearConfirmedAsync() => RunLocalAsync(async repository =>
    {
        if (ActiveSession is not { } session)
            return;
        var id = session.Id;
        await Task.Run(() => repository.ClearChat(id));
        Sessions = await Task.Run(repository.Sessions);
        await LoadSessionAsync(repository, Sessions.Single(item => item.Id == id));
        Input = "";
        Status = "Conversation cleared. Saved summaries and question sets were kept.";
    });

    [RelayCommand]
    private void OpenMcqSettings()
    {
        if (!CanGenerate)
            return;
        if (Attachments.Count == 0)
        {
            Status = "Attach study material to generate questions.";
            return;
        }
        QuestionTopic = "";
        mcqContextMessageId = null;
        ShowMcqSettings = true;
    }

    [RelayCommand]
    private void McqsFromResponse(LearningMessage? response)
    {
        if (response?.CanFollowUp != true)
            return;
        OpenMcqSettings();
        if (ShowMcqSettings)
        {
            QuestionTopic = response.Body[..Math.Min(800, response.Body.Length)];
            mcqContextMessageId = response.Id;
        }
    }

    [RelayCommand]
    private void CloseMcqSettings() => ShowMcqSettings = false;

    [RelayCommand]
    private Task GenerateMcqsAsync()
    {
        if (!ShowMcqSettings)
            return Task.CompletedTask;
        var topic = QuestionTopic.Trim();
        return GenerateAsync(LearningAction.Mcq, $"Generate {QuestionCount} {Difficulty.ToString().ToLowerInvariant()} MCQs.",
            topic.Length == 0 ? "Generate a set of exam questions across the supplied study material."
                : $"Generate exam questions from the supplied passages on this requested topic: {topic}",
            contextMessageId: mcqContextMessageId);
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        var text = Input.Trim();
        if (!CanSend || text.Length == 0) return;
        SearchResults = [];
        var live = ai.ActiveSession;
        if (SearchEnabled)
        {
            await SearchSourcesAsync(text);
            if (SearchResults.Count == 0) return;
            if (live is null || !ReferenceEquals(ai.ActiveSession, live))
            {
                Status = "Search results only.";
                return;
            }
        }
        await GenerateAsync(LearningAction.Question, text, text, true);
    }

    [RelayCommand]
    private Task QuickSummaryAsync() => GenerateAsync(LearningAction.Summary, "Quick Summary",
        "Summarize the selected study materials for exam revision.");

    [RelayCommand]
    private Task ExplainFurtherAsync(LearningMessage? response)
    {
        if (response?.CanFollowUp != true)
            return Task.CompletedTask;
        var text = response.Body[..Math.Min(1400, response.Body.Length)];
        return GenerateAsync(LearningAction.Question, "Explain Further", $"Explain this answer further using the attachments if relevant: {text}",
            contextMessageId: response.Id);
    }

    [RelayCommand]
    private void Stop() => generation?.Cancel();

    [RelayCommand]
    private Task OpenSavedAsync() => RunLocalAsync(async repository =>
    {
        SavedItems = await Task.Run(repository.SavedItems);
        SelectedSummary = null;
        SelectedQuestions = [];
        ShowSaved = true;
    });

    [RelayCommand]
    private void CloseSaved() => ShowSaved = false;

    [RelayCommand]
    private Task ViewSavedAsync(SavedLearningItem? item) => item is null ? Task.CompletedTask : RunLocalAsync(async repository =>
    {
        SelectedSummary = item.Kind == LearningAction.Summary ? await Task.Run(() => repository.ReadSummary(item.Id)) : null;
        SelectedQuestions = item.Kind == LearningAction.Mcq ? await Task.Run(() => repository.ReadQuestions(item.Id)) : [];
    });

    [RelayCommand]
    private Task ToggleFlagAsync(SavedQuestion? question) => question is null ? Task.CompletedTask : RunLocalAsync(async repository =>
    {
        var flagged = !question.Flagged;
        await Task.Run(() => repository.FlagQuestion(question.Id, flagged));
        question.Flagged = flagged;
    });

    [ObservableProperty] private int searchMode;
    public bool CanSend => CanEdit && (ai.IsConnected || SearchEnabled);
    public bool SearchEnabled => SearchMode == 1;
    internal Func<string, CancellationToken, Task<LearningPassage[]>> SearchWikipedia { get; set; } =
        (question, token) => Wikipedia.SearchAsync(question, token);
    [ObservableProperty] private IReadOnlyList<LearningPassage> searchResults = [];

    partial void OnSearchModeChanged(int value)
    {
        OnPropertyChanged(nameof(SearchEnabled));
        OnPropertyChanged(nameof(CanSend));
        Status = "";
        SearchResults = [];
    }

    private async Task SearchSourcesAsync(string question)
    {
        using var stop = new CancellationTokenSource();
        generation = stop;
        IsBusy = IsGenerating = true;
        SearchResults = [];
        Status = "Searching…";
        try
        {
            SearchResults = await SearchWikipedia(question, stop.Token);
            Status = SearchResults.Count == 0 ? "No matches. Try a different query." : "Sources found.";
        }
        catch (OperationCanceledException) { Status = stop.IsCancellationRequested ? "Search stopped." : "Wikipedia timed out. Try again."; }
        catch (System.Net.Http.HttpRequestException error) when ((int?)error.StatusCode == 429)
        {
            Status = "Wikipedia rate limit reached. Try again later.";
        }
        catch (Exception e) when (e is InvalidDataException or IOException or System.Net.Http.HttpRequestException or
            System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            Status = "Wikipedia unavailable. Retry or switch search off.";
        }
        finally
        {
            generation = null;
            IsGenerating = IsBusy = false;
        }
    }

    private async Task GenerateAsync(LearningAction action, string userText, string prompt, bool clearInput = false,
        long? contextMessageId = null)
    {
        if (!CanGenerate || ai.ActiveSession is not { } live || ActiveSession is not { } session)
            return;
        if (action != LearningAction.Question && Attachments.Count == 0)
        {
            Status = "Attach study material first.";
            return;
        }

        var research = clearInput && SearchEnabled ? SearchResults : Array.Empty<LearningPassage>();
        if (!hostedConsent.Allow(live, ConfirmHostedStudy) || !ReferenceEquals(ai.ActiveSession, live))
        {
            Status = "Request canceled. No study content was sent.";
            return;
        }

        using var cancellation = new CancellationTokenSource();
        generation = cancellation;
        IsBusy = true;
        IsGenerating = true;
        Status = "Preparing answer…";
        try
        {
            var id = session.Id;
            var repository = storage.Learning;
            if (contextMessageId is long messageId &&
                await Task.Run(() => repository.HasRemovedSource(id, messageId), cancellation.Token))
            {
                Status = "This response references removed material. Start a new request using the current attachments.";
                return;
            }
            await LearningEngine.GenerateAsync(repository, live, id, action, userText, prompt, QuestionCount, Difficulty,
                (user, assistant) =>
                {
                    if (clearInput)
                    {
                        Input = "";
                        SearchMode = 0;
                    }
                    ShowMcqSettings = false;
                    Messages.Add(user);
                    Messages.Add(assistant);
                    Status = action == LearningAction.Mcq ? "Generating a question set…" : "";
                    ConversationChanged?.Invoke(this, EventArgs.Empty);
                }, notice => Status = notice, cancellation.Token, research);
            Sessions = await Task.Run(() => storage.Learning.Sessions());
            ActiveSession = Sessions.Single(item => item.Id == id);
        }
        catch (OperationCanceledException)
        {
            Status = "Generation stopped.";
        }
        catch (Exception error) when (IsExpected(error))
        {
            Status = ErrorText(error);
        }
        finally
        {
            generation = null;
            IsGenerating = false;
            IsBusy = false;
        }
    }

    private async Task RunLocalAsync(Func<LearningRepository, Task> action)
    {
        if (!CanEdit)
            return;
        IsBusy = true;
        Status = "";
        try { await action(storage.Learning); }
        catch (Exception error) when (IsExpected(error)) { Status = ErrorText(error); }
        finally { IsBusy = false; }
    }

    private static bool IsExpected(Exception error) => error is InvalidDataException or IOException or
        UnauthorizedAccessException or ArgumentException or SqliteException or InvalidOperationException;

    private static string ErrorText(Exception error) => error is InvalidDataException or IOException
        ? error.Message : "The local learning operation could not be completed. Check storage and retry.";
}
