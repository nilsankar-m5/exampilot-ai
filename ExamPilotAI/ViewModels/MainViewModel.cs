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
        new("Performance Report", "Report", "Performance reports will be available with practice history."),
        new("AI Connection", "Connection", "Configure your AI provider and validate the connection."),
        new("Storage Settings", "Storage", "Manage where your learning data is stored."),
        new("Reset All Data", "Reset", "Data reset will be available after reset safeguards are implemented.")
    ]);

    public NavigationPage Subjects => Pages[1];
    public NavigationPage AiConnection => Pages[3];
    public NavigationPage StorageSettings => Pages[4];
    public StudyViewModel? Study { get; }
    public AiConnectionViewModel? Ai { get; }
    public LearningViewModel? Learning { get; }
    [ObservableProperty] private bool isLearning;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    [NotifyPropertyChangedFor(nameof(IsSubjects))]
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
        selectedPage = Pages[0];
    }

    public bool IsHome => SelectedPage == Pages[0];
    public bool IsSubjects => SelectedPage == Subjects;
    public bool IsStorage => SelectedPage == StorageSettings;
    public bool IsAiConnection => SelectedPage == AiConnection;

    partial void OnSelectedPageChanged(NavigationPage value) => IsLearning = false;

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
