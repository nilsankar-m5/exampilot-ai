using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ExamPilotAI.Models;

namespace ExamPilotAI.Services.AI;

internal static partial class McqValidator
{
    internal static IReadOnlyList<int> Counts { get; } = [5, 10, 20, 30];

    internal static IReadOnlyList<GeneratedQuestion> Validate(string response, int count, QuestionDifficulty difficulty,
        IEnumerable<string> allowedSources)
    {
        if (!Counts.Contains(count) || !Enum.IsDefined(difficulty))
            throw new InvalidDataException("Select an approved question count and difficulty.");
        try
        {
            using var document = JsonDocument.Parse(response, new JsonDocumentOptions { MaxDepth = 8 });
            var root = document.RootElement;
            if (!HasFields(root, 1) || root.Property("questions") is not { ValueKind: JsonValueKind.Array } items ||
                items.GetArrayLength() != count)
                throw new InvalidDataException($"The response must contain exactly {count} questions.");

            var sources = allowedSources.ToHashSet(StringComparer.Ordinal);
            var identities = new HashSet<string>(StringComparer.Ordinal);
            var questions = new List<GeneratedQuestion>(count);
            foreach (var item in items.EnumerateArray())
            {
                if (!HasFields(item, 7))
                    throw new InvalidDataException("Each question must contain seven unique schema fields.");
                var question = Field(item, "question", 600);
                var identity = Normalize(question);
                if (identity.Length == 0 || !identities.Add(identity))
                    throw new InvalidDataException("The response contains duplicate or empty questions.");
                var rawOptions = item.Property("options");
                if (rawOptions.ValueKind != JsonValueKind.Array || rawOptions.GetArrayLength() != 4)
                    throw new InvalidDataException("Each question needs exactly four options.");
                var options = rawOptions.EnumerateArray().Select(value => Required(value, 300)).ToArray();
                var optionKeys = options.Select(Normalize).ToArray();
                if (optionKeys.Any(key => key.Length == 0) || optionKeys.Distinct(StringComparer.Ordinal).Count() != 4)
                    throw new InvalidDataException("Each question needs four distinct, nonempty options.");
                var correct = item.Property("correctAnswerIndex");
                if (correct.ValueKind != JsonValueKind.Number || !correct.TryGetInt32(out var answer) || answer is < 0 or > 3)
                    throw new InvalidDataException("Each question needs exactly one valid zero-based answer index.");
                var reportedDifficulty = Field(item, "difficulty", 12);
                if (!Enum.TryParse<QuestionDifficulty>(reportedDifficulty, true, out var level) ||
                    level is not (QuestionDifficulty.Easy or QuestionDifficulty.Medium or QuestionDifficulty.Hard) ||
                    !string.Equals(level.ToString(), reportedDifficulty, StringComparison.OrdinalIgnoreCase) ||
                    difficulty != QuestionDifficulty.Mixed && level != difficulty)
                    throw new InvalidDataException("A question has an invalid or mismatched difficulty.");
                var source = Field(item, "sourceChunkId", 32);
                if (!sources.Contains(source))
                    throw new InvalidDataException("A question cites a passage outside the supplied context.");
                questions.Add(new(question, options, answer, Field(item, "explanation", 600),
                    Field(item, "topic", 120), level, source, identity));
            }
            if (difficulty == QuestionDifficulty.Mixed && questions.Select(question => question.Difficulty).Distinct().Count() < 2)
                throw new InvalidDataException("A mixed set must contain at least two difficulty levels.");
            return questions;
        }
        catch (JsonException)
        {
            throw new InvalidDataException("The provider returned malformed question JSON.");
        }
    }

    private static bool HasFields(JsonElement element, int count)
    {
        if (element.ValueKind != JsonValueKind.Object)
            return false;
        var names = element.EnumerateObject().Select(property => property.Name).ToArray();
        return names.Length == count && names.Distinct(StringComparer.Ordinal).Count() == count;
    }

    private static string Field(JsonElement item, string name, int maximum) => Required(item.Property(name), maximum);

    private static string Required(JsonElement value, int maximum)
    {
        var text = value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;
        if (string.IsNullOrWhiteSpace(text) || text.Length > maximum)
            throw new InvalidDataException("A required question field is empty or too long.");
        return text;
    }

    private static string Normalize(string text) =>
        Whitespace().Replace(text.Normalize(NormalizationForm.FormKC).Trim().TrimEnd('.', '?', '!').Trim(), " ").ToUpperInvariant();

    [GeneratedRegex(@"\s+", RegexOptions.NonBacktracking)]
    private static partial Regex Whitespace();
}
