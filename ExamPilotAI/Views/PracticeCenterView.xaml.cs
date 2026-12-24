using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.ViewModels;

namespace ExamPilotAI.Views;

public partial class PracticeCenterView : UserControl
{
    public PracticeCenterView() => InitializeComponent();

    private MainViewModel? Shell => Window.GetWindow(this)?.DataContext as MainViewModel;

    private void CloseWorkspace(object sender, RoutedEventArgs e)
    {
        if (DataContext is PracticeCenterViewModel { Busy: false } && Shell is { } shell)
        {
            if (shell.SelectedPage == shell.Performance)
                shell.NavigateCommand.Execute(shell.Pages[0]);
            else
                shell.ClosePracticeCommand.Execute(null);
        }
    }

    private async void OpenBank(object sender, RoutedEventArgs e)
    {
        if (Shell is { } shell)
            await shell.OpenBankAsync();
    }

    private async void OpenReport(object sender, RoutedEventArgs e)
    {
        if (Shell is { } shell)
        {
            if (shell.SelectedPage == shell.Performance)
                await shell.OpenPerformanceAsync();
            else
                shell.NavigateCommand.Execute(shell.Performance);
        }
    }

    private async void RevisitTopic(object sender, RoutedEventArgs e)
    {
        if (Shell is { } shell)
            await shell.RevisitTopicAsync();
    }

    private async void ReadReviewTopic(object sender, RoutedEventArgs e)
    {
        if (Shell is { PracticeCenter.ReviewScope: { SubjectId: long subject, TopicId: long topic } } shell)
            await shell.OpenStudyTopicAsync(subject, topic, practise: false);
    }

    private async void OpenTopicBank(object sender, RoutedEventArgs e)
    {
        if (Shell is { PracticeCenter: { RevisitSubject: long subject, RevisitTopic: long topic } } shell)
            await shell.OpenBankAsync(subject, topic);
    }

    private async void ConfirmFinish(object sender, RoutedEventArgs e)
    {
        if (DataContext is not PracticeCenterViewModel { Busy: false } practice)
            return;
        practice.AskFinishCommand.Execute(null);
        practice.SetActive(false);
        if (MessageBox.Show(Window.GetWindow(this), practice.FinishText, "Finish Practice",
                MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes)
        {
            await practice.FinishCommand.ExecuteAsync(null);
            if (practice.Screen == PracticeScreen.Attempt)
                practice.SetActive(true);
        }
        else
        {
            practice.CancelFinishCommand.Execute(null);
            practice.SetActive(true);
        }
    }
}
