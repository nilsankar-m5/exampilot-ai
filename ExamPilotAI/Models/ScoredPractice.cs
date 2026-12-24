namespace ExamPilotAI.Models;

public sealed record BankQuestion(long Id, long SetId, string Key, string Prompt, string[] Options, int CorrectIndex,
    string Explanation, string TopicLabel, string Difficulty, string Filename, int? Page, string? Excerpt,
    long? SubjectId, string SubjectLabel, long? TopicId, bool Flagged, bool SourceAvailable, bool Bookmarked)
{
    public bool CanPractise => !Flagged && SourceAvailable && Options.Length == 4 && CorrectIndex is >= 0 and < 4;
    public string SourceLabel => Page is int page ? $"{Filename} · Page {page}" : Filename;
    public string Availability => Flagged ? "Flagged for review" : !SourceAvailable ? "Source unavailable"
        : !CanPractise ? "Question unavailable" : "";
}

public sealed record PracticeAnswer(int Position, long? QuestionId, string QuestionKey, string Prompt, string[] Options,
    int CorrectIndex, int? SelectedIndex, string Explanation, string Filename, int? Page, string? Excerpt,
    long? SubjectScopeId, long? TopicScopeId, string SubjectLabel, string TopicLabel)
{
    public bool Correct => SelectedIndex == CorrectIndex;
    public string Outcome => SelectedIndex is null ? "Unanswered" : Correct ? "Correct" : "Incorrect";
    public string CorrectAnswer => Options[CorrectIndex];
    public string YourAnswer => SelectedIndex is int index ? Options[index] : "Unanswered";
    public string SourceLabel => Page is int page ? $"{Filename} · Page {page}" : Filename;
}

public sealed record ScoredAttempt(long Id, string Label, DateTimeOffset Started, DateTimeOffset? Finished,
    string State, long ElapsedMilliseconds, IReadOnlyList<PracticeAnswer> Answers)
{
    public PracticeScore Score => PracticeScore.From(Answers);
    public string ElapsedLabel => FormatElapsed(ElapsedMilliseconds);
    public string FinishedLabel => Finished?.ToLocalTime().ToString("g") ?? "";

    internal static string FormatElapsed(long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(milliseconds);
        return $"{(long)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";
    }
}

public readonly record struct PracticeScore(int Presented, int Answered, int Correct)
{
    public int Incorrect => Answered - Correct;
    public int Unanswered => Presented - Answered;
    public double? Accuracy => Answered == 0 ? null : (double)Correct / Answered;
    public string AccuracyLabel => Accuracy is double accuracy ? $"{accuracy:P0} accuracy · {Answered} answered" : "No answers yet";
    public string ScoreLabel => $"{Correct} of {Presented} correct";

    public static PracticeScore From(IEnumerable<PracticeAnswer> answers)
    {
        var presented = 0;
        var answered = 0;
        var correct = 0;
        foreach (var answer in answers)
        {
            presented++;
            if (answer.SelectedIndex.HasValue)
                answered++;
            if (answer.Correct)
                correct++;
        }
        return new(presented, answered, correct);
    }
}

public sealed record PracticeScopeChoice(long? Id, string Label);
public sealed record TopicPracticeSummary(long ScopeId, long? LiveTopicId, long? LiveSubjectId, string Label,
    PracticeScore Score, int DistinctAnswered, int AttemptCount, string Assessment)
{
    public double AccuracyPercent => 100 * (Score.Accuracy ?? 0);
    public string Evidence => $"{DistinctAnswered} distinct questions across {AttemptCount} attempts";
}
