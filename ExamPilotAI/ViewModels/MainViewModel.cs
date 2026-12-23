using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ExamPilotAI.ViewModels;

public sealed record NavigationPage(string Title, string Icon, string Description);

public sealed partial class MainViewModel : ObservableObject
{
    public IReadOnlyList<NavigationPage> Pages { get; } = Array.AsReadOnly<NavigationPage>(
    [
        new("Home", "Home", "Organize your materials and learn at your own pace."),
        new("My Subjects", "Subjects", "Subject management and study materials will be available in the study workspace milestone."),
        new("Performance Report", "Report", "Performance reports will be available with practice history."),
        new("AI Connection", "Connection", "Provider setup will be available in the AI integration milestone."),
        new("Storage Settings", "Storage", "Storage controls will be available in the study workspace milestone."),
        new("Reset All Data", "Reset", "Data reset will be available after reset safeguards are implemented.")
    ]);

    public NavigationPage Subjects => Pages[1];
    public NavigationPage AiConnection => Pages[3];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsHome))]
    private NavigationPage selectedPage;

    [ObservableProperty]
    private bool isSidebarExpanded = true;

    public MainViewModel() => selectedPage = Pages[0];

    public bool IsHome => SelectedPage == Pages[0];

    [RelayCommand]
    private void ToggleSidebar() => IsSidebarExpanded = !IsSidebarExpanded;

    [RelayCommand]
    private void Navigate(NavigationPage? page)
    {
        if (page is not null && Pages.Contains(page))
            SelectedPage = page;
    }
}
