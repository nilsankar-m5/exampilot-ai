using System.Text;

namespace ExamPilotAI.Services.AI;

// Only release text once it cannot be part of a hidden reasoning delimiter.
internal sealed class AnswerFilter
{
    private static readonly string[] Tags = ["think", "thinking", "reasoning", "analysis"];
    private readonly StringBuilder pending = new();
    private int depth;

    internal string Read(string chunk)
    {
        var answer = new StringBuilder();
        foreach (var c in chunk)
        {
            if (pending.Length == 0 && c != '<')
            {
                if (depth == 0) answer.Append(c);
                continue;
            }
            if (c == '<' && pending.Length != 0)
            {
                if (depth == 0) answer.Append(pending);
                pending.Clear();
            }
            pending.Append(c);
            if (pending.Length > 512)
                throw new AiProviderException("Invalid reasoning delimiter.");
            var tag = pending.ToString();
            if (c == '>')
            {
                var closing = tag.StartsWith("</", StringComparison.Ordinal);
                var name = tag[(closing ? 2 : 1)..^1].TrimEnd().Split(' ', '\t', '\n', '\r')[0];
                if (Tags.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    depth = closing ? Math.Max(0, depth - 1) : depth + 1;
                    pending.Clear();
                    continue;
                }
            }
            if (Tags.Any(name => Possible(tag, "<" + name) || Possible(tag, "</" + name))) continue;
            if (depth == 0) answer.Append(tag);
            pending.Clear();
        }
        return answer.ToString();
    }

    private static bool Possible(string token, string prefix) =>
        prefix.StartsWith(token, StringComparison.OrdinalIgnoreCase) ||
        (token.Length > prefix.Length && token.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            && char.IsWhiteSpace(token[prefix.Length]));
}
