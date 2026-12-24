using System.Windows;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using ExamPilotAI.ViewModels;
using ExamPilotAI.Views;

namespace ExamPilotAI;

public partial class MainWindow : Window
{
    public MainWindow(StudyViewModel study, AiConnectionViewModel ai, LearningViewModel? learning = null)
    {
        InitializeComponent();
        var expandedSidebarWidth = Sidebar.Width;
        var viewModel = new MainViewModel(study, ai, learning);
        DataContext = viewModel;
        void SyncPracticeClock() => viewModel.PracticeCenter?.SetActive(
            viewModel.IsPracticeOpen && IsActive && IsVisible && WindowState != WindowState.Minimized);
        var checkpoint = new DispatcherTimer { Interval = TimeSpan.FromSeconds(15) };
        checkpoint.Tick += (_, _) => viewModel.PracticeCenter?.Checkpoint();
        StateChanged += (_, _) => SyncPracticeClock();
        Activated += (_, _) => SyncPracticeClock();
        Deactivated += (_, _) => SyncPracticeClock();
        IsVisibleChanged += (_, _) => SyncPracticeClock();
        if (viewModel.PracticeCenter is { } practice)
            practice.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName == nameof(PracticeCenterViewModel.Screen))
                    SyncPracticeClock();
            };
        checkpoint.Start();
        Closing += (_, args) =>
        {
            args.Cancel = study.IsBusy || learning?.IsBusy == true || viewModel.PracticeCenter?.Busy == true || !study.SaveTopicNoteBeforeClose();
            if (!args.Cancel)
                viewModel.PracticeCenter?.SetActive(false);
            if (learning?.IsGenerating == true)
                learning.StopCommand.Execute(null);
        };
        Closed += (_, _) => { checkpoint.Stop(); ai.Dispose(); };
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsSidebarExpanded))
                ResizeSidebar(viewModel.IsSidebarExpanded ? expandedSidebarWidth : 64);
            if (args.PropertyName == nameof(MainViewModel.IsPracticeOpen))
                SyncPracticeClock();
        };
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
