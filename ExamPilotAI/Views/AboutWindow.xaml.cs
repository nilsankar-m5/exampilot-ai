using System.ComponentModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Navigation;

namespace ExamPilotAI.Views;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        DataContext = typeof(App).Assembly.GetName().Version?.ToString(3);
    }

    private void OpenWebsite(object sender, RequestNavigateEventArgs e)
    {
        e.Handled = true;
        try
        {
            Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        }
        catch (Win32Exception)
        {
            MessageBox.Show(this, "Open https://nilsankar.vercel.app/ in your browser.",
                "ExamPilot AI", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }
}
