using System.Windows;
using ExamPilotAI.Models;

namespace ExamPilotAI.Views;

public partial class LearningMaterialPicker : Window
{
    public LearningMaterialPicker(IReadOnlyList<MaterialChoice> materials)
    {
        InitializeComponent();
        MaterialsList.ItemsSource = materials;
    }

    public long[] SelectedIds => MaterialsList.SelectedItems.OfType<MaterialChoice>().Select(item => item.Id).ToArray();

    private void Accept(object sender, RoutedEventArgs e)
    {
        if (MaterialsList.SelectedItems.Count > 0)
            DialogResult = true;
    }
}
