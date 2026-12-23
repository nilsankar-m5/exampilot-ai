using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.ViewModels;
using Microsoft.Win32;

namespace ExamPilotAI.Views;

public partial class StorageView : UserControl
{
    public StorageView() => InitializeComponent();

    private async void ChangeFolder(object sender, RoutedEventArgs e)
    {
        if (DataContext is not StudyViewModel { IsBusy: false } study)
            return;
        var dialog = new OpenFolderDialog { Title = "Choose a new location for the study library" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            await study.ChangeFolderAsync(dialog.FolderName);
    }
}
