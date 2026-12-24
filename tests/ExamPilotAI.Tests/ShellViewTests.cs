using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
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
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetWindow(IntPtr window, int command);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr GetDlgItem(IntPtr window, int id);

    [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint = "PostMessageW")]
    private static extern bool PostMessage(IntPtr window, int message, int id, IntPtr data);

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
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
        var app = new App();
        app.InitializeComponent();
        var temp = Directory.CreateTempSubdirectory("ExamPilotShell-");
        var library = Path.Combine(temp.FullName, "Library");
        var shutdownMode = app.ShutdownMode;
        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
        try { MeasureLibraryStartup(temp.FullName); }
        finally { app.ShutdownMode = shutdownMode; }
        var database = PracticeMigrationFixture.CreateVersionFiveLibrary(library);
        PracticeMigrationFixture.ApplyEarlyVersionSix(database);
        using var storage = StudyStorage.Open(library, Path.Combine(temp.FullName, "Settings"));
        var study = new StudyViewModel(storage, storage.Repository.ListSubjects());
        using var mockAi = Client(request => Task.FromResult(request.RequestUri!.AbsolutePath switch
        {
            "/api/tags" => Json("""{"models":[{"name":"local-model"}]}"""),
            "/api/show" => Json("""{"capabilities":["completion"]}"""),
            "/api/chat" => StreamResponse("application/x-ndjson", "{\"message\":{\"content\":\"OK\"},\"done\":true}\n"),
            _ => throw new InvalidOperationException("Unexpected mocked Ollama request.")
        }));
        var ai = new AiConnectionViewModel(new AiSettingsStore(Path.Combine(temp.FullName, "AI", "settings.json")), new AiProviderFactory(mockAi));
        var learning = new LearningViewModel(storage, ai, study);
        var shell = new MainWindow(study, ai, learning);
        try
        {
            shell.Show();
            shell.UpdateLayout();
            Assert.Contains(Descendants(shell), element => element is HomeView);
            Assert.DoesNotContain(Descendants(shell).OfType<PracticeCenterView>(), view => view.IsVisible);
            Assert.Contains(Descendants(shell).OfType<Button>(), button => Equals(button.Content, "Start AI Learning") && !button.IsEnabled);

            var sampleButton = new Button();
            foreach (var enabled in new[] { true, false, true })
            {
                sampleButton.IsEnabled = enabled;
                var query = new QueryCursorEventArgs(Mouse.PrimaryDevice, Environment.TickCount)
                    { RoutedEvent = Mouse.QueryCursorEvent };
                sampleButton.RaiseEvent(query);
                Assert.Same(enabled ? Cursors.Hand : Cursors.Arrow, query.Cursor);
            }

            var navigation = Assert.Single(Descendants(shell).OfType<ListBox>(),
                list => AutomationProperties.GetName(list) == "Main navigation");
            Assert.Equal(6, navigation.Items.Count);
            var toggle = Assert.Single(Descendants(shell).OfType<Button>(),
                button => AutomationProperties.GetName(button) == "Toggle sidebar");
            var brand = Assert.Single(Descendants(shell).OfType<TextBlock>(), text => text.Text == "ExamPilot AI");
            Assert.NotNull(shell.Icon);
            var book = Assert.Single(Descendants(shell).OfType<Image>(), icon => AutomationProperties.GetName(icon) == "ExamPilot AI logo");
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
            Assert.Equal(StudyScreen.Workspace, study.Screen);
            Assert.Equal(1, navigation.SelectedIndex);
            Assert.Equal(2, study.Chapters.Count);
            Assert.Equal(3, study.Chapters.Sum(chapter => chapter.Topics.Count));
            Assert.Contains(Descendants(shell).OfType<TextBlock>(), text => text.Text == "Chapter 2 · Decision Making");
            var chapter = Descendants(shell).OfType<Expander>().First();
            Assert.False(chapter.IsExpanded);
            chapter.IsExpanded = true;
            shell.UpdateLayout();
            var searchField = Assert.Single(Descendants(shell).OfType<TextBox>(), input =>
                input.IsVisible && AutomationProperties.GetName(input) == "Search subject materials");
            Assert.True(searchField.Focus());
            Assert.True(searchField.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            Assert.True(FindButton("Search").IsKeyboardFocused);
            var chapterActions = Assert.Single(Descendants(chapter).OfType<Button>(), button =>
                AutomationProperties.GetName(button) == "Chapter actions");
            Assert.True(chapterActions.Focus());
            var invokeMenu = Assert.IsAssignableFrom<IInvokeProvider>(new ButtonAutomationPeer(chapterActions).GetPattern(PatternInterface.Invoke));
            invokeMenu.Invoke();
            WaitForLayout(() => chapterActions.ContextMenu.IsOpen, shell.Dispatcher);
            Assert.Same(study.Chapters[0], chapterActions.ContextMenu.DataContext);
            chapterActions.ContextMenu.IsOpen = false;
            var studyChapter = Assert.Single(Descendants(chapter).OfType<Button>(), button => Equals(button.Content, "Study Chapter"));
            studyChapter.Command.Execute(study.Chapters[0]);
            WaitForLayout(() => study.Screen == StudyScreen.Topic && !study.IsBusy, shell.Dispatcher);
            shell.UpdateLayout();
            Assert.Equal("Meaning of Management", study.ReadingTopic?.Title);
            var contents = Assert.Single(Descendants(shell).OfType<ListBox>(), list => AutomationProperties.GetName(list) == "Chapter contents");
            Assert.Equal(0, contents.SelectedIndex);
            Assert.Contains(Descendants(shell).OfType<TextBlock>(), text => text.IsVisible && text.Text.EndsWith("Page 1", StringComparison.Ordinal));
            var prose = Assert.Single(Descendants(shell).OfType<TextBlock>(), text => text.IsVisible && text.Text.StartsWith("Management is the process", StringComparison.Ordinal));
            Assert.Equal(FontWeights.Normal, prose.FontWeight);
            Assert.DoesNotContain("organizing,\n", prose.Text);
            Assert.False(FindButton("‹ Previous Topic").IsEnabled);
            FindButton("Hide Chapter Contents").Command.Execute(null);
            Assert.False(contents.IsVisible);
            FindButton("Focus Reading Mode").Command.Execute(null);
            Assert.True(study.FocusReading);
            FindButton("Exit Focus Mode").Command.Execute(null);
            Assert.False(study.FocusReading);
            shell.Width = 760;
            shell.UpdateLayout();
            var currentStudyView = Assert.Single(Descendants(shell).OfType<StudyView>());
            Assert.False(currentStudyView.ReaderIsWide);
            var compactContents = FindButton("Contents");
            Assert.Equal("Show Chapter Contents", AutomationProperties.GetName(compactContents));
            compactContents.Command.Execute(null);
            Assert.True(contents.IsVisible);
            toggle.Command.Execute(toggle.CommandParameter);
            WaitForSidebarWidth(sidebar, 64);
            Assert.True(contents.IsVisible);
            toggle.Command.Execute(toggle.CommandParameter);
            WaitForSidebarWidth(sidebar, expandedWidth);
            shell.Width = 1140;
            shell.UpdateLayout();
            Assert.True(currentStudyView.ReaderIsWide);
            shell.Width = 1600;
            shell.UpdateLayout();
            var layout = Assert.Single(Descendants(currentStudyView).OfType<Grid>(), grid => grid.Name == "ReaderLayout");
            var articleTabs = Assert.Single(Descendants(layout).OfType<TabControl>());
            Assert.Equal(currentStudyView.ActualWidth, layout.ActualWidth, precision: 0);
            Assert.InRange(articleTabs.ActualWidth / layout.ActualWidth, 0.74, 0.76);
            Assert.InRange(prose.ActualWidth, 1, 660);
            FindButton("Hide Chapter Contents").Command.Execute(null);
            shell.UpdateLayout();
            Assert.Equal(layout.ActualWidth, articleTabs.ActualWidth, precision: 0);
            FindButton("Focus Reading Mode").Command.Execute(null);
            shell.UpdateLayout();
            Assert.Equal(layout.ActualWidth, articleTabs.ActualWidth, precision: 0);
            FindButton("Exit Focus Mode").Command.Execute(null);
            FindButton("Show Chapter Contents").Command.Execute(null);
            shell.Width = 1140;
            shell.UpdateLayout();
            FindButton("Next Topic ›").Command.Execute(null);
            WaitForLayout(() => study.ReadingTopic?.Title == "Functions of Management" && !study.IsBusy, shell.Dispatcher);
            shell.UpdateLayout();
            Assert.Equal(1, contents.SelectedIndex);
            FindButton("‹ Previous Topic").Command.Execute(null);
            WaitForLayout(() => study.ReadingTopic?.Title == "Meaning of Management" && !study.IsBusy, shell.Dispatcher);
            var readerTabs = Assert.Single(Descendants(shell).OfType<TabControl>(), tabs => tabs.IsVisible);
            readerTabs.SelectedIndex = 1;
            WaitForLayout(() => !study.IsBusy && Descendants(readerTabs).OfType<Button>()
                .Any(button => button.IsVisible && Equals(button.Content, "Reveal Answer")), shell.Dispatcher);
            Assert.DoesNotContain(Descendants(readerTabs).OfType<Button>(), button => Equals(button.Content, "Generate Drafts"));
            Assert.DoesNotContain(Descendants(readerTabs).OfType<TextBlock>(), text => text.IsVisible && text.Text == "SampleStudyMaterial.pdf · Page 1");
            FindButton("Reveal Answer").Command.Execute(null);
            Assert.Contains(Descendants(readerTabs).OfType<TextBlock>(), text => text.IsVisible && text.Text == "SampleStudyMaterial.pdf · Page 1");
            var manage = FindButton("Manage ▾");
            Assert.True(manage.Focus());
            var openManage = Assert.IsAssignableFrom<IInvokeProvider>(new ButtonAutomationPeer(manage).GetPattern(PatternInterface.Invoke));
            openManage.Invoke();
            WaitForLayout(() => manage.ContextMenu.IsOpen, shell.Dispatcher);
            Assert.True(Assert.Single(manage.ContextMenu.Items.OfType<MenuItem>(), item => Equals(item.Header, "Mark Reviewed")).IsEnabled);
            manage.ContextMenu.IsOpen = false;
            var modePicker = Assert.Single(Descendants(readerTabs).OfType<ListBox>(), list => list.IsVisible &&
                AutomationProperties.GetName(list) == "Practice mode");
            foreach (var mode in new[] { 1, 2 })
            {
                modePicker.SelectedIndex = mode;
                WaitForLayout(() => !study.IsBusy && Descendants(readerTabs).OfType<Button>()
                    .Any(button => button.IsVisible && Equals(button.Content, "Reveal Answer")), shell.Dispatcher);
                Assert.DoesNotContain(Descendants(readerTabs).OfType<TextBlock>(), text => text.IsVisible && text.Text == "SampleStudyMaterial.pdf · Page 1");
                FindButton("Reveal Answer").Command.Execute(null);
                Assert.Contains(Descendants(readerTabs).OfType<TextBlock>(), text => text.IsVisible && text.Text == "SampleStudyMaterial.pdf · Page 1");
            }
            readerTabs.SelectedIndex = 2;
            shell.UpdateLayout();
            var notes = Assert.Single(Descendants(readerTabs).OfType<TextBox>(), box => box.IsVisible);
            notes.Text = "Save a note from the reader.";
            FindButton("Save Notes").Command.Execute(null);
            WaitForLayout(() => !study.IsBusy && storage.Repository.ReadTopicNote(study.ReadingTopic!.Id) == notes.Text, shell.Dispatcher);
            FindButton("‹ Back to Subject").Command.Execute(null);
            WaitForLayout(() => study.Screen == StudyScreen.Workspace && !study.IsBusy, shell.Dispatcher);
            study.WorkspaceTab = 1;
            shell.UpdateLayout();
            FindButton("Read Original Text").Command.Execute(study.Materials.Single());
            WaitForLayout(() => study.Screen == StudyScreen.Read && !study.IsBusy, shell.Dispatcher);
            var studyView = Assert.Single(Descendants(shell).OfType<StudyView>());
            Assert.Same(study, studyView.DataContext);
            WaitForLayout(() => Descendants(studyView).OfType<TextBox>().Any(box => box.Text.Length > 0), shell.Dispatcher);
            var reader = Assert.Single(Descendants(studyView).OfType<TextBox>(), box => box.IsVisible);
            Assert.Contains("Introduction to Management", reader.Text);
            var pageChooser = Assert.Single(Descendants(studyView).OfType<ComboBox>());
            pageChooser.SelectedIndex = 1;
            Assert.Contains("Decision Making", reader.Text);
            FindButton("Back to subject").Command.Execute(null);
            study.WorkspaceTab = 2;
            WaitForLayout(() => Descendants(shell).OfType<Button>()
                .Any(button => button.IsVisible && Equals(button.Content, "Reveal Answer")), shell.Dispatcher);
            Assert.True(FindButton("Reveal Answer").IsVisible);
            FindButton("Open Saved Learning").Command.Execute(null);
            WaitForLayout(() => Descendants(shell).OfType<LearningView>().Any(view => view.IsVisible) && !learning.IsBusy, shell.Dispatcher);
            Assert.False(ai.IsConnected);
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
            models.ApplyTemplate();
            Assert.IsType<Border>(models.Template.FindName("Field", models));
            Assert.Equal("#FFDCE3F5", models.Background.ToString());
            models.IsDropDownOpen = true;
            shell.UpdateLayout();
            Assert.True(models.IsDropDownOpen);
            models.IsDropDownOpen = false;
            models.SelectedIndex = 0;
            FindButton("Connect").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForLayout(() => ai.IsConnected, shell.Dispatcher);
            Assert.False(FindButton("Connect").IsEnabled);
            Assert.True(FindButton("Disconnect").IsEnabled);
            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            Assert.True(FindButton("Start AI Learning").IsEnabled);
            Assert.Contains(Descendants(shell).OfType<TextBlock>(), text => text.Text == "Ollama · local-model");
            FindButton("Start AI Learning").Command.Execute(null);
            WaitForLayout(() => learning.ActiveSession is not null && !learning.IsBusy, shell.Dispatcher);
            Assert.Single(Descendants(shell).OfType<LearningView>());
            Assert.False(learning.SearchEnabled);
            learning.SearchMode = 1;
            var queries = new List<string>();
            learning.SearchWikipedia = (query, token) =>
            {
                queries.Add(query);
                return Task.FromResult(Array.Empty<ExamPilotAI.Models.LearningPassage>());
            };
            learning.Input = "review";
            FindButton("Send").Command.Execute(null);
            WaitForLayout(() => !learning.IsBusy, shell.Dispatcher);
            Assert.Equal("review", Assert.Single(queries));
            Assert.Empty(learning.SearchResults);
            Assert.Equal("review", learning.Input);
            learning.Input = "Review only";
            learning.NewChatCommand.Execute(null);
            WaitForLayout(() => !learning.IsBusy, shell.Dispatcher);
            Assert.False(learning.SearchEnabled);
            Assert.Empty(learning.Input);
            var answer = new MarkdownAnswer { Text = "# Heading\n\n**Bold**\n\n- item\n\n|a|b|\n|---|---|\n|1|2|\n\n```cs\nint a;\n```" };
            Assert.Contains(answer.Document.Blocks, block => block is System.Windows.Documents.Table);
            Assert.Contains(answer.Document.Blocks, block => block is System.Windows.Documents.List);
            learning.Input = "Explain ratios.";
            FindButton("Send").Command.Execute(null);
            WaitForLayout(() => learning.Messages.Count == 2 && !learning.IsBusy, shell.Dispatcher);
            Assert.DoesNotContain("General model knowledge", learning.Messages[1].Body);
            Assert.EndsWith("OK", learning.Messages[1].Body);
            navigation.SelectedIndex = 3;
            shell.UpdateLayout();
            FindButton("Disconnect").Command.Execute(null);
            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            Assert.False(FindButton("Start AI Learning").IsEnabled);
            FindButton("Learning History").Command.Execute(null);
            WaitForLayout(() => learning.Messages.Count == 2 && !learning.IsBusy, shell.Dispatcher);
            Assert.False(FindButton("Send").IsEnabled);
            Assert.True(FindButton("Saved Learning").IsEnabled);
            navigation.SelectedIndex = 1;

            AboutWindow? dialog = null;
            string? displayedVersion = null;
            var aboutDisplaysLogo = false;
            shell.Dispatcher.InvokeAsync(() =>
            {
                dialog = shell.OwnedWindows.OfType<AboutWindow>().SingleOrDefault();
                if (dialog is null)
                    return;

                dialog.UpdateLayout();
                displayedVersion = Descendants(dialog).OfType<TextBlock>()
                    .FirstOrDefault(text => text.Text.StartsWith("Version ", StringComparison.Ordinal))?.Text;
                aboutDisplaysLogo = dialog.Icon != null && Descendants(dialog).OfType<Image>()
                    .Any(icon => icon.Source != null && AutomationProperties.GetName(icon) == "ExamPilot AI logo");
                dialog.Close();
            }, DispatcherPriority.Background);
            aboutButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

            Assert.NotNull(dialog);
            Assert.Equal("Version 1.0.0", displayedVersion);
            Assert.True(aboutDisplaysLogo);
            Assert.Equal(1, navigation.SelectedIndex);

            ScoredPracticeTests.SeedQuestions(storage.Repository, storage.Learning, 5);
            navigation.SelectedIndex = 0;
            shell.UpdateLayout();
            FindButton("Learning History").Command.Execute(null);
            WaitForLayout(() => !learning.IsBusy && Descendants(shell).OfType<LearningView>().Any(view => view.IsVisible), shell.Dispatcher);
            FindButton("Saved Learning").Command.Execute(null);
            WaitForLayout(() => !learning.IsBusy && Descendants(shell).OfType<Button>()
                .Any(button => button.IsVisible && Equals(button.Content, "Practise Set")), shell.Dispatcher);
            FindButton("Practise Set").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var practice = Assert.IsType<MainViewModel>(shell.DataContext).PracticeCenter!;
            WaitForLayout(() => !practice.Busy && practice.Screen == PracticeScreen.Attempt, shell.Dispatcher);
            shell.UpdateLayout();
            var practiceView = Assert.Single(Descendants(shell).OfType<PracticeCenterView>(), view => view.IsVisible);
            var options = Descendants(practiceView).OfType<RadioButton>().Where(button => button.IsVisible).ToArray();
            Assert.Equal(4, options.Length);
            Assert.True(options[0].Focus());
            options[0].Command.Execute(options[0].CommandParameter);
            WaitForLayout(() => !practice.Busy && practice.Question?.SelectedIndex == 0, shell.Dispatcher);
            Assert.False(ai.IsConnected);
            Assert.DoesNotContain(Descendants(practiceView).OfType<TextBlock>(), text => text.IsVisible && text.Text.StartsWith("Correct answer", StringComparison.Ordinal));
            practice.AskFinishCommand.Execute(null);
            practice.FinishCommand.Execute(null);
            WaitForLayout(() => !practice.Busy && practice.Screen == PracticeScreen.Results, shell.Dispatcher);
            Assert.Equal(1, practice.Attempt?.Score.Correct);
            FindButton("Performance Report").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            WaitForLayout(() => !practice.Busy && practice.Screen == PracticeScreen.Report, shell.Dispatcher);
            Assert.Single(practice.HistoryRows);
            Assert.Equal("More practice needed", Assert.Single(practice.TopicSummary).Assessment);

            Button FindButton(string label) =>
                Assert.Single(Descendants(shell).OfType<Button>(), button => button.IsVisible && Equals(button.Content, label));

            Assert.Null(System.Windows.Shell.WindowChrome.GetWindowChrome(shell));
            Assert.Equal(WindowStyle.SingleBorderWindow, shell.WindowStyle);
            shell.WindowState = WindowState.Maximized;
            WaitForLayout(() => shell.WindowState == WindowState.Maximized, shell.Dispatcher);
            Assert.True(shell.IsVisible);
            shell.WindowState = WindowState.Normal;
            WaitForLayout(() => shell.WindowState == WindowState.Normal, shell.Dispatcher);
            shell.Width = 960;
            shell.Height = 640;
            shell.UpdateLayout();
            Assert.True(System.Windows.Media.VisualTreeHelper.GetDpi(shell).DpiScaleX > 0);
            var root = Assert.IsAssignableFrom<FrameworkElement>(shell.Content);
            var originalTransform = root.LayoutTransform;
            shell.Width = 1140;
            shell.Height = 740;
            foreach (var scale in new[] { 1.25, 1.5 })
            {
                root.LayoutTransform = new ScaleTransform(scale, scale);
                shell.UpdateLayout();
                Assert.True(sidebar.IsVisible);
                Assert.InRange(sidebar.ActualWidth * scale, 60, shell.ActualWidth / 2);
                Assert.True(toggle.IsEnabled && toggle.IsVisible);
                Assert.True(toggle.Focus());
                Assert.True(toggle.MoveFocus(new TraversalRequest(FocusNavigationDirection.Next)));
            }
            root.LayoutTransform = originalTransform;
            shell.UpdateLayout();
            var beforeReset = Assert.IsType<MainViewModel>(shell.DataContext);
            beforeReset.SelectedPage = beforeReset.Pages[5];
            shell.UpdateLayout();
            var reset = FindButton("Reset All Data");
            var countBefore = storage.Repository.ListSubjects().Count;
            Assert.True(countBefore > 0);
            void AnswerReset(int choice)
            {
                var handle = new System.Windows.Interop.WindowInteropHelper(shell).Handle;
                var responder = Task.Run(() =>
                {
                    for (int i = 0; i < 500; i++)
                    {
                        var dialog = GetWindow(handle, 6);
                        if (dialog != IntPtr.Zero && GetDlgItem(dialog, choice) != IntPtr.Zero)
                            return PostMessage(dialog, 0x0111, choice, IntPtr.Zero);
                        Thread.Sleep(10);
                    }
                    return false;
                });
                Assert.True(reset.IsEnabled);
                var peer = new System.Windows.Automation.Peers.ButtonAutomationPeer(reset);
                ((System.Windows.Automation.Provider.IInvokeProvider)peer).Invoke();
                WaitForLayout(() => responder.IsCompleted, shell.Dispatcher);
                Assert.True(responder.GetAwaiter().GetResult());
            }
            AnswerReset(7); // IDNO
            Assert.Same(beforeReset, shell.DataContext);
            Assert.Equal(countBefore, storage.Repository.ListSubjects().Count);
            AnswerReset(6); // IDYES
            shell.UpdateLayout();
            var refreshed = Assert.IsType<MainViewModel>(shell.DataContext);
            Assert.True(shell.IsVisible && refreshed.IsHome);
            Assert.Empty(refreshed.Study!.SubjectList);
            Assert.Empty(refreshed.Learning!.Messages);
            Assert.Same(ai, refreshed.Ai);
        }
        finally
        {
            shell.Close();
            app.Shutdown();
            storage.Dispose();
            temp.Delete(recursive: true);
            SynchronizationContext.SetSynchronizationContext(null);
        }
    }

    private static Point CenterInSidebar(FrameworkElement element, Border sidebar) =>
        element.TranslatePoint(new Point(element.ActualWidth / 2, element.ActualHeight / 2), sidebar);

    private static void WaitForSidebarWidth(Border sidebar, double width)
    {
        WaitForLayout(() => Math.Abs(sidebar.ActualWidth - width) < 0.05, sidebar.Dispatcher);
        Assert.Equal(width, sidebar.ActualWidth, precision: 1);
    }

    private static void MeasureLibraryStartup(string root)
    {
        using var synthetic = StudyStorage.Open(Path.Combine(root, "Benchmark"), Path.Combine(root, "BenchmarkSettings"));
        var repository = synthetic.Repository;
        for (int i = 0; i < 100; i++)
        {
            var id = repository.SaveSubject(null, $"Subject {i}", null);
            for (int j = 0; j < 3; j++)
                repository.AddMaterial(id, ExamPilotAI.Services.Documents.DocumentImporter.FromPastedText(
                    $"Text {j}", $"Chapter 1: Planning {i} {j}\n" + string.Concat(Enumerable.Repeat("Planning assigns resources to activities. ", 100))));
        }
        var timer = Stopwatch.StartNew();
        using var sample = ExamPilotAI.Services.Documents.DocumentImporter.OpenSample();
        using var data = new MemoryStream();
        sample.CopyTo(data);
        repository.AddMaterial(repository.ListSubjects()[0].Id, ExamPilotAI.Services.Documents.DocumentImporter.FromPdf("Sample.pdf", data.ToArray()));
        var pdf = timer.ElapsedMilliseconds;
        synthetic.Dispose();
        using var mock = Client(_ => throw new InvalidOperationException());
        timer.Restart();
        using var library = StudyStorage.Open(Path.Combine(root, "Benchmark"), Path.Combine(root, "BenchmarkSettings"));
        var study = new StudyViewModel(library, library.Repository.ListSubjects());
        var ai = new AiConnectionViewModel(new AiSettingsStore(Path.Combine(root, "BenchmarkSettings", "mock.json")), new AiProviderFactory(mock));
        var window = new MainWindow(study, ai, new LearningViewModel(library, ai, study));
        try
        {
            window.Show();
            window.UpdateLayout();
            var startup = timer.ElapsedMilliseconds;
            Assert.Equal(100, study.SubjectList.Count);
            Assert.Contains(Descendants(window), item => item is HomeView);
            TestContext.Current.TestOutputHelper!.WriteLine($"pdf={pdf} open-to-home={startup} ms");
        }
        finally { window.Close(); }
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
