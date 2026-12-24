using System.IO;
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
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://en.wikipedia.org/w/api.php?action=query&list=search&format=json&srlimit=4&srprop=snippet&srsearch=" +
            Uri.EscapeDataString(query.Trim()));
        request.Headers.UserAgent.ParseAdd("ExamPilotAI/1.0 (https://github.com/nilsankar-m5/exampilot-ai)");
        using var response = await (client ?? PublicUrlImporter.Client).SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token);
        response.EnsureSuccessStatusCode();
        await response.Content.LoadIntoBufferAsync(262144, token);
        using var json = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(token));
        var results = new List<LearningPassage>();
        foreach (var row in json.RootElement.GetProperty("query").GetProperty("search").EnumerateArray().Take(4))
        {
            var id = row.GetProperty("pageid").GetInt64();
            var title = row.GetProperty("title").GetString();
            var html = new HtmlDocument();
            html.LoadHtml(row.GetProperty("snippet").GetString() ?? "");
            var excerpt = HtmlEntity.DeEntitize(html.DocumentNode.InnerText).Trim();
            if (id <= 0 || string.IsNullOrWhiteSpace(title) || excerpt.Length == 0) continue;
            results.Add(new($"w{id}", $"Wikipedia: {title} {Prefix}{id}", null, excerpt, null, null, null));
        }
        return results.DistinctBy(item => item.Key).ToArray();
    }
}
