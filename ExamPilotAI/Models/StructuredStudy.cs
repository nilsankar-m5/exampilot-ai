namespace ExamPilotAI.Models;

public sealed record StudySourceSpan(int PagePosition, int StartOffset, int Length);
public sealed record StudySourceText(string Filename, int? PageNumber, string Text)
{
    public string Label => PageNumber is int page ? $"{Filename} · Page {page}" : Filename;
}

internal sealed record OutlineTopicDraft(string Title, List<StudySourceSpan> Spans);
internal sealed record OutlineChapterDraft(string Title, string Kind, List<OutlineTopicDraft> Topics);
internal sealed record OutlineDraft(bool IsFallback, IReadOnlyList<OutlineChapterDraft> Chapters);

public sealed record StudyTopic(long Id, string Title, int Number)
{
    public string Heading => $"Topic {Number} · {Title}";
}

public sealed record StudyChapter(long Id, long? MaterialId, string? Filename, string Title, string Kind,
    bool IsFallback, IReadOnlyList<StudyTopic> Topics, int Number)
{
    public string Heading => $"{Kind} {Number} · {Title}";
    public bool HasTopics => Topics.Count > 0;
    public string TopicCountLabel => Topics.Count == 1 ? "1 topic" : $"{Topics.Count} topics";
}
public sealed record SampleStudy(long SubjectId, long MaterialId);
