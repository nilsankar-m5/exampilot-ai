using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ExamPilotAI.Views;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.AI;
using ExamPilotAI.ViewModels;
using Xunit;
using IconPath = System.Windows.Shapes.Path;
using static ExamPilotAI.Tests.AiProviderTests;

namespace ExamPilotAI.Tests;

public sealed class ShellViewTests
{
    [Fact]
    public async Task ShellLoadsHomeNavigatesAndOpensOwnedAboutDialog()
    {
        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try
            {
                VerifyShell();
                completion.SetResult();
            }
            catch (Exception error)
            {
                completion.SetException(error);
            }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        await completion.Task.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken);
    }

    private static void VerifyShell()
    {
        var app = new App();
        app.InitializeComponent();
        var temp = Directory.CreateTempSubdirectory("ExamPilotShell-");
        using var storage = StudyStorage.Open(Path.Combine(temp.FullName, "Library"), Path.Combine(temp.FullName, "Settings"));
        var study = new StudyViewModel(storage, storage.Repository.ListSubjects());
        using var mockAi = Client(request => Task.FromResult(request.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Json("""{"models":[{"name":"local-model"}]}"""),
            "/api/show" => Json("""{"capabilities":["completion"]}"""),
            "/api/chat" => StreamResponse("application/x-ndjson", "{\"message\":{\"content\":\"OK\"},\"done\":true}\n"),
            _ => throw new InvalidOperationException("Unexpected mocked Ollama request.")
        }));
        var ai = new AiConnectionViewModel(new AiSettingsStore(Path.Combine(temp.FullName, "AI", "settings.json")), new AiProviderFactory(mockAi));
        var shell = new MainWindow(study, ai);
        try
        {
            shell.Show();
            shell.UpdateLayout();
            Assert.Contains(Descendants(shell), element => element is HomeView);
            Assert.Contains(Descendants(shell).OfType<Button>(), button => Equals(button.Content, "Start AI Learning") && !button.IsEnabled);

            var navigation = Assert.Single(Descendants(shell).OfType<ListBox>());
            Assert.Equal(6, navigation.Items.Count);
            var toggle = Assert.Single(Descendants(shell).OfType<Button>(),
                button => AutomationProperties.GetName(button) == "Toggle sidebar");
            var brand = Assert.Single(Descendants(shell).OfType<TextBlock>(), text => text.Text == "ExamPilot AI");
            var bookGeometry = shell.FindResource("BookIcon");
            var book = Assert.Single(Descendants(shell).OfType<IconPath>(), icon => ReferenceEquals(icon.Data, bookGeometry));
            var sidebar = Assert.IsType<Border>(shell.FindName("Sidebar"));
            var expandedWidth = sidebar.ActualWidth;
            var aboutButton = Assert.Single(Descendants(shell).OfType<Button>(),
                button => AutomationProperties.GetName(button) == "About");

            toggle.Command.Execute(toggle.CommandParameter);
            WaitForSidebarWidth(sidebar, 64);
            Assert.False(brand.IsVisible);
            Assert.True(toggle.IsVisible);
            Assert.True(book.IsVisible);
            Assert.Equal(32, CenterInSidebar(book, sidebar).X, precision: 1);
            Assert.Equal(32, CenterInSidebar(toggle, sidebar).X, precision: 1);
            Assert.True(CenterInSidebar(book, sidebar).Y < CenterInSidebar(toggle, sidebar).Y);
            var aboutIcon = Assert.Single(Descendants(aboutButton).OfType<IconPath>());
            Assert.Equal(32, CenterInSidebar(aboutIcon, sidebar).X, precision: 1);
            for (var index = 0; index < navigation.Items.Count; index++)
            {
                var item = Assert.IsType<ListBoxItem>(navigation.ItemContainerGenerator.ContainerFromIndex(index));
                Assert.Equal(AutomationProperties.GetName(item), item.ToolTip);
                var icon = Assert.Single(Descendants(item).OfType<IconPath>(), path => path.IsVisible && path.Data is not null);
                Assert.Equal(32, CenterInSidebar(icon, sidebar).X, precision: 1);
                Assert.DoesNotContain(Descendants(item).OfType<TextBlock>(), label => label.IsVisible);
            }

            toggle.Command.Execute(toggle.CommandParameter);
            WaitForSidebarWidth(sidebar, expandedWidth);
            Assert.True(brand.IsVisible);
            Assert.Equal(CenterInSidebar(book, sidebar).Y, CenterInSidebar(toggle, sidebar).Y, precision: 1);
            Assert.True(CenterInSidebar(book, sidebar).X < CenterInSidebar(brand, sidebar).X);
            Assert.True(CenterInSidebar(brand, sidebar).X < CenterInSidebar(toggle, sidebar).X);

            navigation.SelectedIndex = 1;
            shell.UpdateLayout();
            Assert.Contains(Descendants(shell).OfType<TextBlock>(), text =>
                text.Text == "All your subjects and study materials.");

            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            var sample = Assert.Single(Descendants(shell).OfType<Button>(), button => Equals(button.Content, "Try Sample"));
            sample.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForLayout(() => !study.IsBusy, shell.Dispatcher);
            shell.UpdateLayout();
            Assert.Equal(StudyScreen.Read, study.Screen);
            Assert.Equal(1, navigation.SelectedIndex);
            var studyView = Assert.Single(Descendants(shell).OfType<StudyView>());
            Assert.Same(study, studyView.DataContext);
            WaitForLayout(() => Descendants(studyView).OfType<TextBox>().Any(box => box.Text.Length > 0), shell.Dispatcher);
            var reader = Assert.Single(Descendants(studyView).OfType<TextBox>());
            Assert.Contains("Ratios", reader.Text);
            var pageChooser = Assert.Single(Descendants(studyView).OfType<ComboBox>());
            pageChooser.SelectedIndex = 1;
            Assert.Contains("Successive Changes", reader.Text);
            navigation.SelectedIndex = 4;
            shell.UpdateLayout();
            Assert.Contains(Descendants(shell).OfType<TextBox>(), box => box.Text == storage.Folder);
            navigation.SelectedIndex = 3;
            shell.UpdateLayout();
            Assert.Single(Descendants(shell).OfType<AiConnectionView>());
            Assert.Contains(Descendants(shell).OfType<Button>(), button => Equals(button.Content, "Connect") && button.IsEnabled);
            Assert.Contains(Descendants(shell).OfType<Button>(), button => Equals(button.Content, "Disconnect") && !button.IsEnabled);
            Assert.Contains(Descendants(shell).OfType<TextBox>(), box => box.Text == "http://localhost:11434");

            FindButton("Refresh Models").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForLayout(() => ai.Models.Count == 1 && !ai.IsRefreshing, shell.Dispatcher);
            var models = Assert.Single(Descendants(shell).OfType<ComboBox>(),
                combo => AutomationProperties.GetName(combo) == "Installed model");
            Assert.Equal(-1, models.SelectedIndex);
            models.SelectedIndex = 0;
            FindButton("Connect").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForLayout(() => ai.IsConnected, shell.Dispatcher);
            Assert.False(FindButton("Connect").IsEnabled);
            Assert.True(FindButton("Disconnect").IsEnabled);
            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            Assert.True(FindButton("Start AI Learning").IsEnabled);
            Assert.Contains(Descendants(shell).OfType<TextBlock>(), text => text.Text == "Ollama · local-model");
            navigation.SelectedIndex = 3;
            shell.UpdateLayout();
            FindButton("Disconnect").Command.Execute(null);
            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            Assert.False(FindButton("Start AI Learning").IsEnabled);
            navigation.SelectedIndex = 1;

            AboutWindow? dialog = null;
            string? displayedVersion = null;
            var aboutDisplaysBook = false;
            shell.Dispatcher.InvokeAsync(() =>
            {
                dialog = shell.OwnedWindows.OfType<AboutWindow>().SingleOrDefault();
                if (dialog is null)
                    return;

                dialog.UpdateLayout();
                displayedVersion = Descendants(dialog).OfType<TextBlock>()
                    .FirstOrDefault(text => text.Text.StartsWith("Version ", StringComparison.Ordinal))?.Text;
                aboutDisplaysBook = Descendants(dialog).OfType<IconPath>()
                    .Any(icon => ReferenceEquals(icon.Data, bookGeometry));
                dialog.Close();
            }, DispatcherPriority.Background);
            aboutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.NotNull(dialog);
            Assert.Equal("Version 1.0.0", displayedVersion);
            Assert.True(aboutDisplaysBook);
            Assert.Equal(1, navigation.SelectedIndex);

            Button FindButton(string label) =>
                Assert.Single(Descendants(shell).OfType<Button>(), button => Equals(button.Content, label));
        }
        finally
        {
            shell.Close();
            app.Shutdown();
            storage.Dispose();
            temp.Delete(recursive: true);
        }
    }

    private static Point CenterInSidebar(FrameworkElement element, Border sidebar) =>
        element.TranslatePoint(new Point(element.ActualWidth / 2, element.ActualHeight / 2), sidebar);

    private static void WaitForSidebarWidth(Border sidebar, double width)
    {
        WaitForLayout(() => Math.Abs(sidebar.ActualWidth - width) < 0.05, sidebar.Dispatcher);
        Assert.Equal(width, sidebar.ActualWidth, precision: 1);
    }

    private static void WaitForLayout(Func<bool> ready, Dispatcher dispatcher)
    {
        var frame = new DispatcherFrame();
        var stopwatch = Stopwatch.StartNew();
        var timer = new DispatcherTimer(DispatcherPriority.Background, dispatcher) { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += (_, _) =>
        {
            if (ready() || stopwatch.Elapsed >= TimeSpan.FromSeconds(5))
                frame.Continue = false;
        };
        timer.Start();
        try
        {
            Dispatcher.PushFrame(frame);
        }
        finally
        {
            timer.Stop();
        }

        Assert.True(ready(), "The expected WPF state was not reached.");
    }

    private static IEnumerable<DependencyObject> Descendants(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var descendant in Descendants(child))
                yield return descendant;
        }
    }
}
