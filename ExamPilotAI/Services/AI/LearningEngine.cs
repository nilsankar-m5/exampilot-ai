using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Text;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.Services.AI;

internal static class LearningEngine
{
    internal static async Task GenerateAsync(LearningRepository repository, AiSession ai, long sessionId,
        LearningAction action, string userText, string prompt, int count, QuestionDifficulty difficulty,
        Action<LearningMessage, LearningMessage> started, Action<string> status, CancellationToken cancellationToken)
    {
        if (action == LearningAction.Mcq && (!McqValidator.Counts.Contains(count) || !Enum.IsDefined(difficulty)))
            throw new InvalidDataException("Select an approved question count and difficulty.");
        var context = await Task.Run(() =>
        {
            var history = action == LearningAction.Question ? repository.RecentMessages(sessionId) : [];
            var retrievalQuery = prompt.Length > 500 ? prompt[..500] : prompt;
            if (action == LearningAction.Question && history.LastOrDefault(item => item.Role == "user").Text is { Length: > 0 } previous)
                retrievalQuery += " " + previous;
            var passages = repository.Retrieve(sessionId, retrievalQuery, action != LearningAction.Question);
            return (history, passages);
        }, cancellationToken);
        var prepared = LearningPrompt.Create(action, prompt, context.history, context.passages, count, difficulty, ai.Limits);
        var turn = await Task.Run(() => repository.BeginTurn(sessionId, action, userText, prepared.Sources), cancellationToken);
        var assistant = new LearningMessage(turn.MessageId, "assistant", "", "streaming", action.ToString());
        started(new LearningMessage(0, "user", userText, "complete", action.ToString()), assistant);
        var buffer = new StringBuilder();
        var paintClock = Stopwatch.StartNew();
        var checkpoint = Stopwatch.StartNew();
        try
        {
            var attempts = action == LearningAction.Mcq ? 2 : 1;
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                if (attempt > 0)
                {
                    buffer.Clear();
                    assistant.Body = "";
                    status("The generated set failed validation. Making one corrective attempt…");
                    prepared = LearningPrompt.Create(action, prompt, context.history, prepared.Sources,
                        count, difficulty, ai.Limits, corrective: true);
                }

                await foreach (var chunk in ai.StreamAsync(prepared.Request, cancellationToken).WithCancellation(cancellationToken))
                {
                    if (buffer.Length + chunk.Length > 120_000)
                        throw new InvalidDataException("The AI response exceeded the supported size.");
                    buffer.Append(chunk);
                    if (action != LearningAction.Mcq && (assistant.Body.Length == 0 || paintClock.ElapsedMilliseconds >= 45))
                    {
                        assistant.Body = Display(buffer.ToString(), prepared.Sources, action);
                        paintClock.Restart();
                    }
                    if (checkpoint.ElapsedMilliseconds >= 900)
                    {
                        var draft = Display(buffer.ToString(), prepared.Sources, action);
                        await Task.Run(() => repository.SaveProgress(turn, draft, "streaming"));
                        checkpoint.Restart();
                    }
                }
                cancellationToken.ThrowIfCancellationRequested();

                if (action == LearningAction.Mcq)
                {
                    try
                    {
                        var questions = McqValidator.Validate(buffer.ToString(), count, difficulty, prepared.Sources.Select(source => source.Key));
                        await Task.Run(() => repository.CompleteQuestions(turn, questions, difficulty), cancellationToken);
                        assistant.Body = $"Saved {questions.Count} questions. Open Saved Learning to review this set.";
                    }
                    catch (Exception error) when (error is InvalidDataException || error is SqliteException { SqliteExtendedErrorCode: 2067 })
                    {
                        if (attempt == 0)
                            continue;
                        throw new InvalidDataException("The question set was invalid or contained previously saved questions. No new questions were saved.");
                    }
                }
                else
                {
                    if (string.IsNullOrWhiteSpace(buffer.ToString()))
                        throw new InvalidDataException("The model returned no readable text.");
                    var rendered = LearningPrompt.RenderCitations(buffer.ToString(), prepared.Sources);
                    var complete = Display(buffer.ToString(), prepared.Sources, action);
                    if (action == LearningAction.Summary)
                        await Task.Run(() => repository.CompleteSummary(turn, complete, rendered.References), cancellationToken);
                    else
                        await Task.Run(() => repository.SaveProgress(turn, complete, "complete"), cancellationToken);
                    assistant.Body = complete;
                }
                assistant.State = "complete";
                status("");
                return;
            }
        }
        catch (OperationCanceledException)
        {
            assistant.Body = Display(buffer.ToString(), prepared.Sources, action);
            assistant.State = "partial";
            await Task.Run(() => repository.SaveProgress(turn, assistant.Body, assistant.State));
            status("Generation stopped. Any partial response was kept.");
        }
        catch (Exception error) when (error is InvalidDataException or IOException or SqliteException
            or HttpRequestException or AiProviderException or InvalidOperationException)
        {
            var problem = error is InvalidDataException or AiProviderException ? error.Message
                : "Could not finish the request. Check the provider connection or local storage and retry.";
            var partial = action != LearningAction.Mcq && buffer.Length > 0
                ? Display(buffer.ToString(), prepared.Sources, action) : "";
            assistant.Body = partial.Length > 0 ? partial : problem;
            assistant.State = "failed";
            await Task.Run(() => repository.SaveProgress(turn, assistant.Body, assistant.State));
            status(problem);
        }
    }

    private static string Display(string text, IReadOnlyList<LearningPassage> sources, LearningAction action)
    {
        if (action == LearningAction.Mcq)
            return text;
        if (action == LearningAction.Question && sources.Count == 0 && !string.IsNullOrWhiteSpace(text))
            return "General model knowledge · no relevant attached passage was retrieved.\n\n"
                + LearningPrompt.RenderCitations(text, sources).Text;
        var rendered = LearningPrompt.RenderCitations(text, sources);
        return rendered.References.Length == 0 ? rendered.Text : rendered.Text + "\n\nStudy sources\n" + rendered.References;
    }
}
