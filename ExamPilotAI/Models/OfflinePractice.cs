namespace ExamPilotAI.Models;

public enum OfflinePracticeMode { Flashcard, Cloze, QuestionAnswer }

public sealed record PracticeScope(long SubjectId, long ChapterId, long? TopicId = null);

public sealed record PracticePassage(long TopicId, string Topic, string Filename, int? Page, string Text, long MaterialId)
{
    public string SourceLabel => Page is int page ? $"{Filename} · Page {page}" : Filename;
    public string ChoiceLabel => $"{Topic} · {SourceLabel}";
}

public sealed record PracticeDraft(OfflinePracticeMode Mode, string Prompt, string Answer, PracticePassage Source, string Excerpt);

public sealed record OfflinePracticeItem(long Id, OfflinePracticeMode Mode, string Prompt, string Answer, bool Reviewed,
    long? ChapterId, long? TopicId, string Filename, int? Page, string Excerpt)
{
    public string SourceLabel => Page is int page ? $"{Filename} · Page {page}" : Filename;
    public string ReviewLabel => Reviewed ? "Reviewed" : "Generated draft";
}
