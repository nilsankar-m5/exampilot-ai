using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ExamPilotAI.ViewModels;
using ExamPilotAI.Views;

namespace ExamPilotAI;

public partial class MainWindow : Window
{
    private double expandedSidebarWidth;

    private void ResetLibrary()
    {
        var model = (MainViewModel)DataContext;
        if (model.Study is not { } study || study.IsBusy || model.Learning?.IsBusy == true ||
            model.PracticeCenter?.Busy == true || !study.SaveTopicNoteBeforeClose())
        {
            MessageBox.Show(this, "Finish active work and save notes before resetting.");
            return;
        }
        if (MessageBox.Show(this, "Permanently remove all study materials and notes, chats, summaries, questions, bookmarks and attempts from this library? Original files, AI settings, keys and storage location will stay. You will return to Home.",
            "Reset All Data", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { study.ResetConfirmed(); }
        catch (Exception error) when (error is Microsoft.Data.Sqlite.SqliteException or InvalidOperationException or System.IO.IOException)
        {
            MessageBox.Show(this, "Reset failed. Check the storage drive and try again.");
            return;
        }
        RefreshLibrary(study, model.Ai!);
    }

    internal void RefreshLibrary(StudyViewModel study, AiConnectionViewModel ai)
    {
        var storage = study.Library;
        var fresh = new StudyViewModel(storage, []);
        BindWorkspace(fresh, ai, new LearningViewModel(storage, ai, fresh));
    }

    private void BindWorkspace(StudyViewModel study, AiConnectionViewModel ai, LearningViewModel? learning)
    {
        var model = new MainViewModel(study, ai, learning) { ResetCommand = new CommunityToolkit.Mvvm.Input.RelayCommand(ResetLibrary) };
        DataContext = model;
        ResizeSidebar(expandedSidebarWidth);
        if (model.PracticeCenter is { } practice)
            practice.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(PracticeCenterViewModel.Screen)) SyncPracticeClock();
            };
        model.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsSidebarExpanded))
                ResizeSidebar(model.IsSidebarExpanded ? expandedSidebarWidth : 64);
            if (args.PropertyName == nameof(MainViewModel.IsPracticeOpen)) SyncPracticeClock();
        };
    }

    private MainViewModel Current => (MainViewModel)DataContext;

    private void SyncPracticeClock() => Current.PracticeCenter?.SetActive(
        Current.IsPracticeOpen && IsActive && IsVisible && WindowState != WindowState.Minimized);

    public MainWindow(StudyViewModel study, AiConnectionViewModel ai, LearningViewModel? learning = null)
    {
        InitializeComponent();
        expandedSidebarWidth = Sidebar.Width;
        BindWorkspace(study, ai, learning);
        var checkpoint = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        checkpoint.Tick += (_, _) => Current.PracticeCenter?.Checkpoint();
        StateChanged += (_, _) => SyncPracticeClock();
        Activated += (_, _) => SyncPracticeClock();
        Deactivated += (_, _) => SyncPracticeClock();
        IsVisibleChanged += (_, _) => SyncPracticeClock();
        checkpoint.Start();
        Closing += (_, args) =>
        {
            var viewModel = Current;
            var currentLearning = viewModel.Learning;
            args.Cancel = viewModel.Study!.IsBusy || currentLearning?.IsBusy == true || viewModel.PracticeCenter?.Busy == true || !viewModel.Study.SaveTopicNoteBeforeClose();
            if (!args.Cancel)
                viewModel.PracticeCenter?.SetActive(false);
            if (currentLearning?.IsGenerating == true)
                currentLearning.StopCommand.Execute(null);
        };
        Closed += (_, _) => { checkpoint.Stop(); ai.Dispose(); };
    }

    private void ResizeSidebar(double targetWidth)
    {
        var startWidth = Sidebar.Width;
        Sidebar.BeginAnimation(WidthProperty, null);
        Sidebar.Width = targetWidth;
        if (SystemParameters.ClientAreaAnimation)
        {
            Sidebar.BeginAnimation(WidthProperty, new DoubleAnimation(
                startWidth, targetWidth, TimeSpan.FromMilliseconds(180))
            {
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut },
                FillBehavior = FillBehavior.Stop
            });
        }
    }

    private void OpenAbout(object sender, RoutedEventArgs e) =>
        new AboutWindow { Owner = this }.ShowDialog();
}
