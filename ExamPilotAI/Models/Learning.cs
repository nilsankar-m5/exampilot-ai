using CommunityToolkit.Mvvm.ComponentModel;

namespace ExamPilotAI.Models;

public enum LearningAction { Question, Summary, Mcq }
public enum QuestionDifficulty { Easy, Medium, Hard, Mixed }

public sealed record LearningSession(long Id, string Title);
public sealed record LearningAttachment(long Id, string Name, string? Subject);
public sealed record MaterialChoice(long Id, string Name, string Subject)
{
    public string Label => $"{Subject} · {Name}";
}

public sealed record LearningPassage(
    string Key, string Name, int? Page, string Text, long? SubjectId, long? MaterialId, long? DocumentId)
{
    public string Label => Page is int page ? $"{Name} · page {page}" : Name;
}

public sealed record LearningTurn(long GenerationId, long MessageId);

public sealed partial class LearningMessage(long id, string role, string body, string state, string? kind)
    : ObservableObject
{
    public long Id { get; } = id;
    public string Role { get; } = role;
    public string? Kind { get; } = kind;
    public bool IsAssistant => Role == "assistant";
    public string Speaker => IsAssistant ? "ExamPilot AI" : "You";

    [ObservableProperty] private string body = body;
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanFollowUp))]
    [NotifyPropertyChangedFor(nameof(StateLabel))]
    private string state = state;

    public bool CanFollowUp => IsAssistant && State == "complete" && Kind != nameof(LearningAction.Mcq);
    public string StateLabel => State switch
    {
        "streaming" => "Generating…",
        "partial" => Kind == nameof(LearningAction.Mcq) ? "Stopped · unvalidated draft" : "Stopped · partial response",
        "failed" => "Generation did not complete",
        _ => ""
    };
}

public sealed record GeneratedQuestion(string Question, string[] Options, int CorrectAnswerIndex,
    string Explanation, string Topic, QuestionDifficulty Difficulty, string SourceChunkId, string Identity);

public sealed record SavedLearningItem(long Id, LearningAction Kind, string Label);
public sealed record SavedSummary(string Body, string Citations);
public sealed partial class SavedQuestion(long id, string question, string[] options, int correctAnswerIndex,
    string explanation, string topic, string difficulty, string source, bool flagged) : ObservableObject
{
    public long Id { get; } = id;
    public string Question { get; } = question;
    public string[] Options { get; } = options;
    public string Answer { get; } = options[correctAnswerIndex];
    public string Explanation { get; } = explanation;
    public string TopicAndDifficulty { get; } = $"{topic} · {difficulty}";
    public string Source { get; } = source;
    [ObservableProperty] private bool flagged = flagged;
}
