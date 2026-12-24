using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ExamPilotAI.ViewModels;

public sealed record NavigationPage(string Title, string Icon, string Description);

public sealed partial class MainViewModel : ObservableObject
{
    public IReadOnlyList<NavigationPage> Pages { get; } = Array.AsReadOnly<NavigationPage>(
    [
        new("Home", "Home", "Organize your materials and learn at your own pace."),
        new("My Subjects", "Subjects", "All your subjects and study materials."),
        new("Performance Report", "Report", "Review your completed MCQ practice."),
        new("AI Connection", "Connection", "Configure your AI provider and validate the connection."),
        new("Storage Settings", "Storage", "Manage where your learning data is stored."),
        new("Reset All Data", "Reset", "Clear the current learning library.")
    ]);

    public NavigationPage Subjects => Pages[1];
    public NavigationPage Performance => Pages[2];
    public NavigationPage AiConnection => Pages[3];
    public NavigationPage StorageSettings => Pages[4];
    public StudyViewModel? Study { get; }
    public AiConnectionViewModel? Ai { get; }
    public LearningViewModel? Learning { get; }
    public PracticeCenterViewModel? PracticeCenter { get; }
    [ObservableProperty] private bool isLearning;
    [ObservableProperty] private bool isPracticeOpen;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    [NotifyPropertyChangedFor(nameof(IsSubjects))]
    [NotifyPropertyChangedFor(nameof(IsReset))]
    [NotifyPropertyChangedFor(nameof(IsStorage))]
    [NotifyPropertyChangedFor(nameof(IsAiConnection))]
    private NavigationPage selectedPage;

    [ObservableProperty]
    private bool isSidebarExpanded = true;

    public MainViewModel(StudyViewModel? study = null, AiConnectionViewModel? ai = null, LearningViewModel? learning = null)
    {
        Study = study;
        Ai = ai;
        Learning = learning;
        PracticeCenter = study?.CreatePracticeCenter();
        if (study is not null)
            study.ScoredPracticeIsBusy = () => PracticeCenter?.Busy == true;
        selectedPage = Pages[0];
    }

    public bool IsHome => SelectedPage == Pages[0];
    public bool IsSubjects => SelectedPage == Subjects;
    public System.Windows.Input.ICommand? ResetCommand { get; init; }
    public bool IsReset => SelectedPage == Pages[5];
    public bool IsStorage => SelectedPage == StorageSettings;
    public bool IsAiConnection => SelectedPage == AiConnection;

    partial void OnSelectedPageChanged(NavigationPage value)
    {
        IsLearning = false;
        ClosePractice();
        if (value == Performance)
            _ = OpenPerformanceAsync();
    }

    internal async Task OpenBankAsync(long? subjectId = null, long? topicId = null)
    {
        if (PracticeCenter is null || Study?.IsBusy == true)
            return;
        IsPracticeOpen = true;
        await PracticeCenter.OpenBankAsync(subjectId, topicId);
    }

    internal async Task PractiseSetAsync(long setId)
    {
        if (PracticeCenter is null || Study?.IsBusy == true)
            return;
        IsPracticeOpen = true;
        await PracticeCenter.PractiseSetAsync(setId);
    }

    internal async Task OpenPerformanceAsync()
    {
        if (PracticeCenter is null || Study?.IsBusy == true)
            return;
        IsPracticeOpen = true;
        await PracticeCenter.OpenReportAsync();
    }

    [RelayCommand]
    private void ClosePractice()
    {
        PracticeCenter?.SetActive(false);
        IsPracticeOpen = false;
    }

    internal Task RevisitTopicAsync() =>
        PracticeCenter is { RevisitSubject: long subjectId, RevisitTopic: long topicId }
            ? OpenStudyTopicAsync(subjectId, topicId, practise: true) : Task.CompletedTask;

    internal async Task OpenStudyTopicAsync(long subjectId, long topicId, bool practise)
    {
        if (Study is null || Study.IsBusy)
            return;
        var subject = Study.SubjectList.FirstOrDefault(item => item.Id == subjectId);
        if (subject is null)
            return;
        SelectedPage = Subjects;
        ClosePractice();
        await Study.OpenSubjectCommand.ExecuteAsync(subject);
        var topic = Study.Chapters.SelectMany(chapter => chapter.Topics).FirstOrDefault(item => item.Id == topicId);
        if (topic is null)
            return;
        await Study.StudyTopicCommand.ExecuteAsync(topic);
        Study.ReadingTab = practise ? 1 : 0;
    }

    [RelayCommand]
    private async Task OpenLearningAsync()
    {
        if (Learning is null)
            return;
        IsLearning = true;
        await Learning.OpenAsync();
    }

    [RelayCommand]
    private async Task OpenSavedStudyLearningAsync()
    {
        if (Learning is null)
            return;
        await OpenLearningAsync();
        await Learning.OpenSavedCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private void CloseLearning() => IsLearning = false;

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void Navigate(NavigationPage? page)
    {
        if (page is not null && Pages.Contains(page))
            SelectedPage = page;
    }
}
