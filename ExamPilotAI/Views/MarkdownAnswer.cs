using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using ExamPilotAI.Services.AI;
using Markdig;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
using MD = Markdig.Extensions.Tables;
using Table = System.Windows.Documents.Table;

namespace ExamPilotAI.Views;

public sealed class MarkdownAnswer : FlowDocumentScrollViewer
{
    private static readonly MarkdownPipeline Pipeline = new MarkdownPipelineBuilder().DisableHtml().UsePipeTables().Build();
    public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string),
        typeof(MarkdownAnswer), new PropertyMetadata("", (sender, args) => ((MarkdownAnswer)sender).Render(args.NewValue as string ?? "")));
    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }

    public MarkdownAnswer()
    {
        IsToolBarVisible = false;
        VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
        HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;

    }

    private void Render(string text)
    {
        var document = new FlowDocument { PagePadding = new Thickness(0), FontFamily = FontFamily,
            FontSize = FontSize, Foreground = Foreground };
        try
        {
            var split = text.LastIndexOf("\n\nSources\n", StringComparison.Ordinal);
            if (DataContext is ExamPilotAI.Models.LearningPassage)
            {
                var result = new Paragraph { Margin = new Thickness(0) };
                AddReference(text, result.Inlines);
                document.Blocks.Add(result);
            }
            else if (DataContext is ExamPilotAI.Models.LearningMessage { IsAssistant: false })
                document.Blocks.Add(new Paragraph(new Run(text)));
            else if (split < 0)
                Append(Markdown.Parse(text, Pipeline), document.Blocks);
            else
            {
                Append(Markdown.Parse(text[..split], Pipeline), document.Blocks);
                foreach (var line in text[split..].Split('\n', StringSplitOptions.RemoveEmptyEntries))
                {
                    var paragraph = new Paragraph { Margin = new Thickness(0, 2, 0, 2) };
                    AddReference(line, paragraph.Inlines);
                    document.Blocks.Add(paragraph);
                }
            }
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            document.Blocks.Clear();
            document.Blocks.Add(new Paragraph(new Run(text)));
        }
        Document = document;
    }

    private static void Append(ContainerBlock blocks, BlockCollection target)
    {
        foreach (var block in blocks)
        {
            switch (block)
            {
                case CodeBlock code:
                    target.Add(new Paragraph(new Run(code.Lines.ToString())) { FontFamily = new FontFamily("Consolas"),
                        Background = Brushes.AliceBlue, Padding = new Thickness(8) });
                    break;
                case LeafBlock leaf when leaf.Inline != null:
                    var p = new Paragraph { Margin = new Thickness(0, 2, 0, 6) };
                    if (leaf is HeadingBlock heading)
                    {
                        p.FontWeight = FontWeights.SemiBold;
                        p.FontSize = Math.Max(16, 24 - heading.Level * 2);
                    }
                    AddText(leaf.Inline, p.Inlines);
                    target.Add(p);
                    break;
                case ListBlock items:
                    var list = new List { MarkerStyle = items.IsOrdered ? TextMarkerStyle.Decimal : TextMarkerStyle.Disc };
                    foreach (var item in items.OfType<ListItemBlock>())
                    {
                        var entry = new ListItem();
                        Append(item, entry.Blocks);
                        list.ListItems.Add(entry);
                    }
                    target.Add(list);
                    break;
                case MD.Table grid:
                    var table = new Table { CellSpacing = 2 };
                    var group = new TableRowGroup();
                    table.RowGroups.Add(group);
                    foreach (var row in grid.OfType<MD.TableRow>())
                    {
                        var line = new TableRow();
                        group.Rows.Add(line);
                        foreach (var cell in row.OfType<MD.TableCell>())
                        {
                            var field = new TableCell { Padding = new Thickness(5),
                                Background = row.IsHeader ? Brushes.Lavender : Brushes.WhiteSmoke };
                            Append(cell, field.Blocks);
                            line.Cells.Add(field);
                        }
                    }
                    target.Add(table);
                    break;
                case ContainerBlock nested:
                    Append(nested, target);
                    break;
            }
        }
    }

    private static void AddText(ContainerInline content, InlineCollection output)
    {
        foreach (var part in content)
        {
            switch (part)
            {
                case LiteralInline literal:
                    output.Add(new Run(literal.Content.ToString()));
                    break;
                case CodeInline code:
                    output.Add(new Run(code.Content) { FontFamily = new FontFamily("Consolas") });
                    break;
                case LineBreakInline br:
                    output.Add(br.IsHard ? new LineBreak() : new Run(" "));
                    break;
                case ContainerInline nested:
                    Span span = nested is EmphasisInline e ? e.DelimiterCount >= 2 ? new Bold() : new Italic() : new Span();
                    AddText(nested, span.Inlines);
                    output.Add(span);
                    break;
            }
        }
    }

    private static void AddReference(string line, InlineCollection output)
    {
        var index = line.LastIndexOf(" https://", StringComparison.Ordinal);
        if (index < 0 || !Uri.TryCreate(line[(index + 1)..], UriKind.Absolute, out var destination))
        {
            output.Add(new Run(line));
            return;
        }
        string url;
        try { url = ExamPilotAI.Services.Documents.PublicUrlImporter.ValidateUri(destination).AbsoluteUri; }
        catch (System.IO.InvalidDataException) { output.Add(new Run(line)); return; }
        var link = new Hyperlink(new Run(line[..index].TrimEnd())) { ToolTip = url };
        link.Click += (_, _) =>
        {
            if (MessageBox.Show($"Open this address in your browser?\n{url}", "Open source", MessageBoxButton.YesNo,
                MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (System.ComponentModel.Win32Exception) { MessageBox.Show("Unable to open your browser."); }
        };
        output.Add(link);
    }
}
