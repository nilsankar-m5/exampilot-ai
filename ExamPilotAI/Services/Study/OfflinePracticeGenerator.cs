using System.Text.RegularExpressions;
using ExamPilotAI.Models;

namespace ExamPilotAI.Services.Study;

internal static partial class OfflinePracticeGenerator
{
    public const string Blank = "____";

    internal static IReadOnlyList<PracticeDraft> Generate(IEnumerable<PracticePassage> passages, OfflinePracticeMode mode)
    {
        var candidates = passages.SelectMany(passage => Candidates(passage, mode));
        if (mode == OfflinePracticeMode.Cloze)
            candidates = candidates.GroupBy(item => Key(item.Answer))
                .Where(group => group.Select(item => Key(item.Prompt)).Distinct().Take(2).Count() == 1)
                .Select(group => group.First());
        return candidates
            .GroupBy(item => Key(item.Prompt))
            .Where(group => group.Select(item => Key(item.Answer)).Distinct().Take(2).Count() == 1)
            .Select(group => group.First())
            .Take(200).ToArray();
    }

    internal static bool IsCorrect(string expected, string entered) =>
        !string.IsNullOrWhiteSpace(entered) && Key(expected) == Key(entered);

    internal static string Key(string value) => CollapseWhitespace(value).ToUpperInvariant();

    private static string CollapseWhitespace(string value) => Whitespace().Replace(value.Trim(), " ");

    private static IEnumerable<PracticeDraft> Candidates(PracticePassage passage, OfflinePracticeMode mode)
    {
        if (mode == OfflinePracticeMode.QuestionAnswer)
            foreach (Match pair in ExplicitPair().Matches(passage.Text))
            {
                var question = CollapseWhitespace(pair.Groups["question"].Value);
                var answer = CollapseWhitespace(pair.Groups["answer"].Value);
                if (question.EndsWith('?') && HasWords(question, 3) && HasWords(answer, 2))
                    yield return new(mode, question, answer, passage, pair.Value.Trim());
            }

        foreach (var raw in SentenceBreak().Split(passage.Text))
        {
            var excerpt = raw.Trim();
            if (excerpt.Length is < 18 or > 560)
                continue;
            var sentence = CollapseWhitespace(excerpt);
            var match = Definition().Match(sentence);
            if (match.Success)
            {
                var term = match.Groups["term"].Value;
                var answer = match.Groups["answer"].Value;
                if (!IsMeaningfulTerm(term) || !HasWords(answer, 3) || Uncertain().IsMatch(answer) ||
                    ContainsTerm(answer, term))
                    continue;

                yield return mode switch
                {
                    OfflinePracticeMode.Flashcard => new(mode, term, answer, passage, excerpt),
                    OfflinePracticeMode.Cloze => new(mode, Blank + sentence[term.Length..], term, passage, excerpt),
                    _ => new(mode, $"How does the source define {term}?", answer, passage, excerpt)
                };
                continue;
            }
            if (mode != OfflinePracticeMode.QuestionAnswer)
                continue;
            var fact = ExplicitFact().Match(sentence);
            if (!fact.Success)
                continue;
            var subject = fact.Groups["term"].Value;
            var predicate = fact.Groups["answer"].Value;
            if (!IsMeaningfulTerm(subject) || !HasWords(predicate, 2) || Uncertain().IsMatch(predicate))
                continue;
            var verb = fact.Groups["verb"].Value;
            yield return new(mode, $"What does {subject} {verb[..^1]}?", predicate, passage, excerpt);
        }
    }

    private static bool IsMeaningfulTerm(string term) =>
        term.Length >= 3 && Words().Matches(term).Count <= 6 && !VagueSubject().IsMatch(term);

    private static bool HasWords(string text, int count) => Words().Matches(text).Count >= count;

    private static bool ContainsTerm(string text, string term)
    {
        var index = text.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        return index >= 0 && (index == 0 || !char.IsLetterOrDigit(text[index - 1])) &&
            (index + term.Length == text.Length || !char.IsLetterOrDigit(text[index + term.Length]));
    }

    private const string Term = @"(?<term>[\p{L}][\p{L}\p{N}'’ -]{1,62}?)";

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex Words();
    [GeneratedRegex(@"(?<=[.!?])\s+|\r?\n[ \t]*\r?\n")]
    private static partial Regex SentenceBreak();
    [GeneratedRegex("^" + Term + @" (?:is defined as|are defined as|refers to|means|is|are) (?<answer>[^?]+?)\.$")]
    private static partial Regex Definition();
    [GeneratedRegex("^" + Term + @" (?<verb>sets|includes|requires|uses|measures|supports|records) (?<answer>[^?]+?)\.$")]
    private static partial Regex ExplicitFact();
    [GeneratedRegex(@"(?im)^\s*(?:Q|Question):[ \t]*(?<question>[^\r\n]{5,300})\r?\n[ \t]*(?:A|Answer):[ \t]*(?<answer>[^\r\n]{3,500})")]
    private static partial Regex ExplicitPair();
    [GeneratedRegex(@"^(?:it|its|this|that|these|those|they|their|there|which|what|some|many|most|one|another|we|our|you|your|he|his|she|her|both|the following|a number of)\b", RegexOptions.IgnoreCase)]
    private static partial Regex VagueSubject();
    [GeneratedRegex(@"\b(?:might|perhaps|possibly|sometimes|or maybe|something|anything|it depends)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Uncertain();
}
