using System.Diagnostics;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using ExamPilotAI.Views;
using Xunit;
using IconPath = System.Windows.Shapes.Path;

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
        var shell = new MainWindow();
        try
        {
            shell.Show();
            shell.UpdateLayout();
            Assert.Contains(Descendants(shell), element => element is HomeView);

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
                text.Text.StartsWith("Subject management", StringComparison.Ordinal));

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
        }
        finally
        {
            shell.Close();
            app.Shutdown();
        }
    }

    private static Point CenterInSidebar(FrameworkElement element, Border sidebar) =>
        element.TranslatePoint(new Point(element.ActualWidth / 2, element.ActualHeight / 2), sidebar);

    private static void WaitForSidebarWidth(Border sidebar, double width)
    {
        var frame = new DispatcherFrame();
        var stopwatch = Stopwatch.StartNew();
        var timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(20) };
        timer.Tick += (_, _) =>
        {
            if (Math.Abs(sidebar.ActualWidth - width) < 0.05 || stopwatch.Elapsed >= TimeSpan.FromSeconds(2))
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

        Assert.Equal(width, sidebar.ActualWidth, precision: 1);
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
