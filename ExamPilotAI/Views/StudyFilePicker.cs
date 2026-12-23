using System.Windows;
using Microsoft.Win32;

namespace ExamPilotAI.Views;

internal static class StudyFilePicker
{
    internal static string[]? Browse(Window owner)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "Study materials|*.pdf;*.txt|PDF documents|*.pdf|Plain text|*.txt",
            Multiselect = true,
            CheckFileExists = true
        };
        return dialog.ShowDialog(owner) == true ? dialog.FileNames : null;
    }

    internal static void SetDropEffect(DragEventArgs e, bool available)
    {
        e.Effects = available && e.Data.GetDataPresent(DataFormats.FileDrop)
            ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }
}
