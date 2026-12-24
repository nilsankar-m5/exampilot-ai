using System.IO;
using System.Text.RegularExpressions;
using System.Net.Http;
using System.Text.Json;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using HtmlAgilityPack;

namespace ExamPilotAI.Services.AI;

internal static class Wikipedia
{
    internal const string Prefix = "https://en.wikipedia.org/?curid=";

    internal static async Task<LearningPassage[]> SearchAsync(string query, CancellationToken token, HttpClient? client = null)
    {
        if (string.IsNullOrWhiteSpace(query)) return [];
        var topic = Regex.Replace(query.Trim(), @"^(?:please\s+)?(?:what (?:is|are)|explain|describe|define|tell me about)\s+(?:the\s+)?", "", RegexOptions.IgnoreCase | RegexOptions.NonBacktracking);
        topic = Regex.Replace(topic, @"(?:\s+and why (?:is it|are they) important|\s+in simple terms|\s+for my exam|[?.!])+$", "", RegexOptions.IgnoreCase).Trim();
        if (topic.Length == 0 || topic.Count(c => c == '"') % 2 != 0) topic = query.Trim();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        for (int attempt = 0; ; attempt++)
        {
            deadline.Token.ThrowIfCancellationRequested();
            try { return await FetchAsync(topic, deadline.Token, client); }
            catch (HttpRequestException error) when (attempt == 0 && error.StatusCode is null or System.Net.HttpStatusCode.RequestTimeout
                or System.Net.HttpStatusCode.InternalServerError or System.Net.HttpStatusCode.BadGateway or System.Net.HttpStatusCode.GatewayTimeout
                or System.Net.HttpStatusCode.ServiceUnavailable or System.Net.HttpStatusCode.TooManyRequests)
            {
                var delay = error.Data["delay"] is TimeSpan wait ? wait : TimeSpan.FromMilliseconds(350);
                if (delay > TimeSpan.FromSeconds(10)) throw;
                await Task.Delay(delay > TimeSpan.Zero ? delay : TimeSpan.FromMilliseconds(100), deadline.Token);
            }
        }
    }

    private static async Task<LearningPassage[]> FetchAsync(string query, CancellationToken token, HttpClient? client)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://en.wikipedia.org/w/api.php?action=query&list=search&format=json&srlimit=8&srprop=snippet&srsearch=" +
            Uri.EscapeDataString(query.Trim()));
        request.Headers.UserAgent.ParseAdd("ExamPilotAI/1.0 (https://github.com/nilsankar-m5/exampilot-ai)");
        using var response = await (client ?? PublicUrlImporter.Client).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        if (!response.IsSuccessStatusCode)
        {
            var error = new HttpRequestException("Wikipedia search failed.", null, response.StatusCode);
            var retry = response.Headers.RetryAfter;
            if (retry?.Delta is TimeSpan delay) error.Data["delay"] = delay;
            else if (retry?.Date is DateTimeOffset date) error.Data["delay"] = date - DateTimeOffset.UtcNow;
            throw error;
        }
        await response.Content.LoadIntoBufferAsync(262144, token);
        using var json = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        var terms = Regex.Matches(query.ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(m => m.Value)
            .Where(t => t is not ("a" or "an" or "the" or "of" or "and" or "in" or "to" or "is" or "how" or "does")).Distinct().ToArray();
        var results = new List<LearningPassage>();
        foreach (var row in json.RootElement.GetProperty("query").GetProperty("search").EnumerateArray().Take(8))
        {
            var id = row.GetProperty("pageid").GetInt64();
            var title = row.GetProperty("title").GetString();
            var html = new HtmlDocument();
            html.LoadHtml(row.GetProperty("snippet").GetString() ?? "");
            var excerpt = HtmlEntity.DeEntitize(html.DocumentNode.InnerText).Trim();
            if (id <= 0 || string.IsNullOrWhiteSpace(title) || excerpt.Length == 0) continue;
            if (title.Contains("(disambiguation)", StringComparison.OrdinalIgnoreCase)) continue;
            var words = Regex.Matches((title + " " + excerpt).ToLowerInvariant(), @"[\p{L}\p{N}]+").Select(m => m.Value).ToHashSet();
            if (terms.Length > 0 && terms.Count(words.Contains) < Math.Min(2, terms.Length)) continue;
            results.Add(new($"w{id}", $"Wikipedia: {title} {Prefix}{id}", null, excerpt, null, null, null));
        }
        return results.DistinctBy(item => item.Key)
            .OrderByDescending(item => item.Name.StartsWith($"Wikipedia: {query} ", StringComparison.OrdinalIgnoreCase))
            .ThenByDescending(item => terms.Count(term => item.Name.Contains(term, StringComparison.OrdinalIgnoreCase)))
            .Take(4).ToArray();
    }
}
