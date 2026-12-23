using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Data;
using ExamPilotAI.Models;

namespace ExamPilotAI.Views;

public sealed partial class StudyParagraphsConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is StudySourceText source ? Format(source) : Array.Empty<string>();

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        Binding.DoNothing;

    internal static IReadOnlyList<string> Format(StudySourceText source)
    {
        var paragraphs = ParagraphBreak().Split(source.Text.ReplaceLineEndings("\n").Trim('\n'));
        // PDF extraction supplies page numbers. Text and URL imports retain their authored line breaks.
        return source.PageNumber.HasValue ? paragraphs.SelectMany(ReflowPageParagraph).ToArray() : paragraphs;
    }

    private static IEnumerable<string> ReflowPageParagraph(string paragraph)
    {
        var lines = paragraph.Split('\n');
        var display = new StringBuilder(lines[0]);
        var preservingList = IsStructuredLine(lines[0]);
        for (var index = 1; index < lines.Length; index++)
        {
            var previous = lines[index - 1].TrimEnd();
            var line = lines[index];
            var structured = IsStructuredLine(line);
            preservingList |= structured;
            var continuation = !preservingList && previous.Length >= 28 && previous.Any(char.IsLower) && line.Length > 0 &&
                char.IsLower(line[0]) && (char.IsLetterOrDigit(previous[^1]) || previous[^1] == ',');
            // A hard break after a complete prose sentence can separate reading paragraphs.
            if (!preservingList && SentenceEnd().IsMatch(previous) && line.Length > 0 && char.IsUpper(line[0]))
            {
                yield return display.ToString();
                display.Clear().Append(line);
                continue;
            }
            display.Append(continuation ? ' ' : '\n').Append(line);
        }
        yield return display.ToString();
    }

    private static bool IsStructuredLine(string line) =>
        line.Length > 0 && (char.IsWhiteSpace(line[0]) || ListMarker().IsMatch(line) ||
            line.Contains('|') || line.Contains("  ", StringComparison.Ordinal));

    [GeneratedRegex(@"\n[^\S\n]*\n(?:[^\S\n]*\n)*")]
    private static partial Regex ParagraphBreak();

    [GeneratedRegex(@"^(?:[-*#•▪‣–—]\s|#{2,6}\s|(?:\d+(?:\.\d+)*|[A-Za-z])[.)]\s)")]
    private static partial Regex ListMarker();

    [GeneratedRegex(@"(?:\b\p{Ll}{4,}\.|\p{Ll}[!?])$")]
    private static partial Regex SentenceEnd();
}
