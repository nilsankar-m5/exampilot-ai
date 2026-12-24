using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.ViewModels;

namespace ExamPilotAI.Views;

public partial class AiConnectionView : UserControl
{
    public AiConnectionView() => InitializeComponent();

    private void ShowPrivacy(object sender, RoutedEventArgs e) =>
        MessageBox.Show(Window.GetWindow(this),
            "Connect sends a short test without study data and may use credits. Each learning request sends the current prompt and relevant attached passages to your provider. Explicit follow-ups include the selected response. Earlier turns stay local. Hosted providers require confirmation before first study use and after destination changes. Provider terms apply.\n\nSearch defaults to Off. When Wikipedia Search is selected, Send shares the current question and your IP address with Wikipedia even without AI. You will be asked before the first search each app session. With AI connected, relevant results accompany that same question to your AI provider. Opening a link launches your browser.",
            "Privacy & Data Usage", MessageBoxButton.OK, MessageBoxImage.Information);

    private void ArrangeCards(object sender, SizeChangedEventArgs e)
    {
        var wide = e.NewSize.Width >= 700;
        DiagnosticsColumn.Width = wide ? new GridLength(2, GridUnitType.Star) : new GridLength(0);
        Grid.SetColumn(DiagnosticsCard, wide ? 1 : 0);
        Grid.SetRow(DiagnosticsCard, wide ? 0 : 1);
        DiagnosticsCard.Margin = wide ? new Thickness(14, 0, 0, 0) : new Thickness(0, 14, 0, 0);
    }

    private void ProviderChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ReferenceEquals(sender, e.Source))
            ApiKeyBox?.Clear();
    }

    private void EndpointChanged(object sender, TextChangedEventArgs e) => ApiKeyBox?.Clear();

    private async void RefreshModels(object sender, RoutedEventArgs e)
    {
        if (DataContext is AiConnectionViewModel model)
            await model.RefreshAsync(ApiKeyBox.Password);
    }

    private async void Connect(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AiConnectionViewModel model)
            return;
        await model.ConnectAsync(ApiKeyBox.Password);
        if (model.IsConnected)
            ApiKeyBox.Clear();
    }

    private async void ResetKey(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AiConnectionViewModel model || !model.CanEdit)
            return;
        var answer = MessageBox.Show(Window.GetWindow(this), "Clear the saved API key for this provider?",
            "Reset API Key", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
        if (answer == MessageBoxResult.Yes)
        {
            ApiKeyBox.Clear();
            await model.ResetKeyAsync();
        }
    }

    private void CopyReport(object sender, RoutedEventArgs e)
    {
        if (DataContext is not AiConnectionViewModel model)
            return;
        try
        {
            Clipboard.SetText(model.Report.ToCopyText());
            model.Notice = "Diagnostics copied.";
        }
        catch (ExternalException)
        {
            model.Notice = "The clipboard is busy. Try copying the report again.";
        }
    }
}
