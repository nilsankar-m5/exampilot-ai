using ExamPilotAI.Models;

namespace ExamPilotAI.Services.Study;

public sealed record PracticeHistoryRow(ScoredAttempt Attempt, PracticeScore Score)
{
    public string Label => $"{Attempt.Label} · {Score.Correct}/{Score.Presented} correct";
    public string Details => $"{Attempt.FinishedLabel} · {Attempt.ElapsedLabel}";
    public double AccuracyPercent => 100 * (Score.Accuracy ?? 0);
}

public sealed record SubjectPracticeSummary(string Label, PracticeScore Score);

internal sealed record PracticeReport(PracticeScore Score, IReadOnlyList<PracticeHistoryRow> History,
    IReadOnlyList<SubjectPracticeSummary> Subjects, IReadOnlyList<TopicPracticeSummary> Topics, int Bookmarks, long? ElapsedMilliseconds)
{
    public static PracticeReport Create(IReadOnlyList<ScoredAttempt> history,
        IReadOnlyDictionary<long, (long? SubjectId, long? TopicId, string Label)> scopes,
        IReadOnlySet<long> flags, long? subject, long? topic, int bookmarks)
    {
        var rows = history.SelectMany(attempt => attempt.Answers.Select(answer => (Attempt: attempt, Answer: answer)))
            .Where(row => (!subject.HasValue || (row.Answer.SubjectScopeId ?? 0) == subject) &&
                (!topic.HasValue || (row.Answer.TopicScopeId ?? 0) == topic)).ToArray();
        var attempts = rows.GroupBy(row => row.Attempt.Id)
            .Select(group => new PracticeHistoryRow(group.First().Attempt, PracticeScore.From(group.Select(row => row.Answer))))
            .OrderByDescending(row => row.Attempt.Finished).ThenByDescending(row => row.Attempt.Id).ToArray();
        var subjects = rows.GroupBy(row => row.Answer.SubjectScopeId)
            .Select(group => new SubjectPracticeSummary(group.Key is long key
                ? scopes.GetValueOrDefault(key).Label ?? group.First().Answer.SubjectLabel : "Unassigned source",
                PracticeScore.From(group.Select(row => row.Answer))))
            .OrderBy(item => item.Label).ToArray();
        var topics = rows.Where(row => row.Answer.TopicScopeId.HasValue)
            .GroupBy(row => row.Answer.TopicScopeId!.Value)
            .Select(group =>
            {
                var answered = group.Where(row => row.Answer.SelectedIndex.HasValue &&
                    (row.Answer.QuestionId is not long id || !flags.Contains(id))).ToArray();
                var latest = answered.OrderByDescending(row => row.Attempt.Finished).ThenByDescending(row => row.Attempt.Id)
                    .DistinctBy(row => row.Answer.QuestionKey).ToArray();
                var attemptCount = answered.Select(row => row.Attempt.Id).Distinct().Count();
                var accuracy = latest.Length == 0 ? 0 : (double)latest.Count(row => row.Answer.Correct) / latest.Length;
                var assessment = latest.Length < 5 || attemptCount < 2 ? "More practice needed"
                    : accuracy < 0.60 ? "Revisit" : accuracy >= 0.80 ? "Strong" : "Keep practising";
                var scope = scopes.GetValueOrDefault(group.Key);
                return new TopicPracticeSummary(group.Key, scope.TopicId, scope.SubjectId, scope.Label ?? group.First().Answer.TopicLabel,
                    PracticeScore.From(group.Select(row => row.Answer)), latest.Length, attemptCount, assessment);
            }).OrderBy(row => row.Assessment != "Revisit").ThenBy(row => row.Score.Accuracy).ThenBy(row => row.Label).ToArray();
        return new(PracticeScore.From(rows.Select(row => row.Answer)), attempts, subjects, topics, bookmarks,
            subject.HasValue || topic.HasValue ? null : attempts.Sum(row => row.Attempt.ElapsedMilliseconds));
    }
}
