using System.Windows;
using System.Windows.Media.Animation;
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
        Closing += (_, args) =>
        {
            args.Cancel = study.IsBusy || learning?.IsBusy == true || !study.SaveTopicNoteBeforeClose();
            if (learning?.IsGenerating == true)
                learning.StopCommand.Execute(null);
        };
        Closed += (_, _) => ai.Dispose();
        viewModel.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(MainViewModel.IsSidebarExpanded))
                ResizeSidebar(viewModel.IsSidebarExpanded ? expandedSidebarWidth : 64);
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
