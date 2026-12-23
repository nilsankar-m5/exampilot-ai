using System.Text.RegularExpressions;
using ExamPilotAI.Models;

namespace ExamPilotAI.Services.Documents;

internal static partial class StudyOutlineParser
{
    internal static OutlineDraft Parse(IReadOnlyList<MaterialPage> pages)
    {
        var chapters = new List<OutlineChapterDraft>();
        OutlineChapterDraft? chapter = null;
        OutlineTopicDraft? topic = null;
        var foundHeading = false;
        for (var page = 0; page < pages.Count; page++)
        {
            var text = pages[page].Text;
            var lines = Lines().Matches(text);
            var previousEnd = 0;
            for (var index = 0; index < lines.Count; index++)
            {
                var line = lines[index];
                if (!TryHeading(text, lines, index, out var heading, out var lastLine))
                    continue;
                AddSpan(page, text, previousEnd, line.Index);
                if (heading.Kind == "Topic")
                {
                    chapter ??= AddChapter("Study material", "Chapter");
                    topic = new(heading.Title, []);
                    chapter.Topics.Add(topic);
                }
                else
                {
                    chapter = AddChapter(heading.Title, heading.Kind);
                    topic = null;
                }
                foundHeading = true;
                index = lastLine;
                previousEnd = lines[index].Index + lines[index].Length;
            }
            AddSpan(page, text, previousEnd, text.Length);
        }

        if (chapters.Count == 0)
            AddChapter("Unstructured material", "Chapter").Topics.Add(new("Reading text", []));
        else if (!foundHeading)
        {
            var fallback = chapters[0];
            chapters[0] = fallback with { Title = "Unstructured material",
                Topics = [fallback.Topics[0] with { Title = "Reading text" }] };
        }
        return new(!foundHeading, chapters);

        OutlineChapterDraft AddChapter(string title, string kind)
        {
            var draft = new OutlineChapterDraft(title, kind, []);
            chapters.Add(draft);
            return draft;
        }

        void AddSpan(int page, string text, int from, int to)
        {
            while (from < to && char.IsWhiteSpace(text[from]))
                from++;
            while (to > from && char.IsWhiteSpace(text[to - 1]))
                to--;
            if (from == to)
                return;
            chapter ??= AddChapter("Study material", "Chapter");
            if (topic is null)
            {
                topic = new("Overview", []);
                chapter.Topics.Add(topic);
            }
            topic.Spans.Add(new(page, from, to - from));
        }
    }

    private static bool TryHeading(string page, MatchCollection lines, int index, out (string Kind, string Title) heading, out int last)
    {
        heading = default;
        last = index;
        var text = lines[index].Value.Trim();
        var explicitHeading = Explicit().Match(text);
        if (explicitHeading.Success)
        {
            var label = explicitHeading.Groups["kind"].Value;
            var title = explicitHeading.Groups["title"].Value.Trim();
            var separator = explicitHeading.Groups["separator"].Value;
            if (title.Length > 140 || (title.Length > 0 && separator.Trim().Length == 0 && !char.IsUpper(title[0])))
                return false;
            if (index + 1 < lines.Count)
            {
                var next = lines[index + 1].Value.Trim();
                if (LooksLikeContinuation(next) &&
                    (title.Length == 0 || (index + 2 < lines.Count && IsBlankLineBefore(page, lines, index + 2) &&
                        !IsBlankLineBefore(page, lines, index + 1) && EndsWithJoiner(title))))
                {
                    title = (title + " " + next).Trim();
                    last++;
                }
            }
            heading = (char.ToUpperInvariant(label[0]) + label[1..].ToLowerInvariant(),
                title.Length == 0 ? text.TrimEnd(':', '-', '–', '—').TrimEnd() : title);
            return true;
        }

        // Only infer a heading from dotted numbering when the layout separates the line from body text.
        var numbered = NumberedTopic().Match(text);
        if (numbered.Success && LooksLikeContinuation(numbered.Groups["title"].Value) &&
            (index == 0 || IsBlankLineBefore(page, lines, index)))
        {
            heading = ("Topic", numbered.Groups["title"].Value.Trim());
            return true;
        }
        var markdown = Markdown().Match(text);
        if (markdown.Success)
        {
            heading = (markdown.Groups["level"].Length == 2 ? "Chapter" : "Topic", markdown.Groups["title"].Value.Trim());
            return true;
        }
        return false;
    }

    private static bool IsBlankLineBefore(string page, MatchCollection lines, int index)
    {
        var last = lines[index - 1];
        var gap = page.AsSpan(last.Index + last.Length, lines[index].Index - last.Index - last.Length);
        var breaks = 0;
        for (var i = 0; i < gap.Length; i++)
        {
            if (gap[i] == '\r' || (gap[i] == '\n' && (i == 0 || gap[i - 1] != '\r')))
                breaks++;
        }
        return breaks > 1;
    }

    private static bool LooksLikeContinuation(string text) =>
        text.Length is > 0 and <= 100 && char.IsUpper(text[0]) && !text.EndsWith('.') &&
        !Explicit().IsMatch(text) && !NumberedTopic().IsMatch(text) && !Markdown().IsMatch(text) &&
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length <= 9;

    private static bool EndsWithJoiner(string title) => title.EndsWith(" of", StringComparison.OrdinalIgnoreCase) ||
        title.EndsWith(" and", StringComparison.OrdinalIgnoreCase) || title.EndsWith(" to", StringComparison.OrdinalIgnoreCase) ||
        title.EndsWith(" for", StringComparison.OrdinalIgnoreCase) || title.EndsWith(" the", StringComparison.OrdinalIgnoreCase);

    [GeneratedRegex(@"[^\r\n]+")]
    private static partial Regex Lines();

    [GeneratedRegex(@"^(?<kind>Chapter|Unit|Topic)\s+(?:\d{1,3}(?:\.\d{1,3})?|[IVXLCDM]{1,8})(?!\w|\.\d)(?<separator>\s*[:.\-–—]\s*|\s+|$)(?<title>.*)$",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Explicit();

    [GeneratedRegex(@"^[1-9]\d{0,2}\.[1-9]\d{0,2}(?:\.[1-9]\d{0,2})?\s+(?<title>.+)$")]
    private static partial Regex NumberedTopic();

    [GeneratedRegex(@"^(?<level>#{2,3})\s+(?<title>\S.{0,139})$")]
    private static partial Regex Markdown();
}
