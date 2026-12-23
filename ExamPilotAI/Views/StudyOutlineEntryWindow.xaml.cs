using System.Windows;
using System.Windows.Controls;
using ExamPilotAI.Models;

namespace ExamPilotAI.Views;

public partial class StudyOutlineEntryWindow : Window
{
    private sealed record PageOption(string Label, StudySourceSpan Span);
    private sealed record SourceOption(string Label, long? Id);
    private readonly Func<long, Task<IReadOnlyList<MaterialPage>>>? readPages;
    private bool loading;

    public StudyOutlineEntryWindow(string title, string initial)
    {
        InitializeComponent();
        Title = title;
        Entry.Text = initial;
        Loaded += (_, _) => { Entry.Focus(); Entry.SelectAll(); };
    }

    public StudyOutlineEntryWindow(string title, string initial, IReadOnlyList<Material> materials, long? defaultId,
        Func<long, Task<IReadOnlyList<MaterialPage>>> readPages) : this(title, initial)
    {
        this.readPages = readPages;
        SourcePicker.Visibility = Visibility.Visible;
        var options = new List<SourceOption> { new("No linked source", null) };
        options.AddRange(materials.Select(material => new SourceOption(material.DisplayName, material.Id)));
        SourceChoice.ItemsSource = options;
        Loaded += (_, _) => SourceChoice.SelectedItem = options.FirstOrDefault(option => option.Id == defaultId) ?? options[0];
    }

    public string EntryTitle => Entry.Text.Trim();
    public long? SelectedMaterialId => (SourceChoice.SelectedItem as SourceOption)?.Id;
    public StudySourceSpan? SelectedSpan => (PageChoice.SelectedItem as PageOption)?.Span;

    private async void SelectSource(object sender, SelectionChangedEventArgs e)
    {
        Notice.Text = "";
        PageChoice.ItemsSource = null;
        PagePicker.Visibility = Visibility.Collapsed;
        if (readPages is null || SelectedMaterialId is not long id)
            return;

        loading = true;
        SourceChoice.IsEnabled = false;
        try
        {
            var pages = await readPages(id);
            PageChoice.ItemsSource = pages.Select((page, index) =>
                new PageOption(page.Heading, new StudySourceSpan(index, 0, page.Text.Length)))
                .Where(choice => choice.Span.Length > 0).ToArray();
            PageChoice.SelectedIndex = 0;
            PagePicker.Visibility = Visibility.Visible;
            Notice.Text = SelectedSpan is null ? "This source has no available text. Choose another source or no linked source." : "";
        }
        finally
        {
            loading = false;
            SourceChoice.IsEnabled = true;
        }
    }

    private void Save(object sender, RoutedEventArgs e)
    {
        if (EntryTitle.Length == 0)
        {
            Notice.Text = "Enter a title.";
            return;
        }
        if (loading)
            return;
        if (SelectedMaterialId.HasValue && SelectedSpan is null)
        {
            Notice.Text = "Select a page with study text.";
            return;
        }
        DialogResult = true;
    }
}
