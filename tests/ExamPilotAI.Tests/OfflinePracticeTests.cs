using System.IO;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.Study;
using ExamPilotAI.ViewModels;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class OfflinePracticeTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("ExamPilotOffline-").FullName;

    [Fact]
    public void GeneratesDeterministicSourceBackedModesAndRejectsAmbiguity()
    {
        const string text = """
            Spaced repetition is a review method with increasing intervals.
            Spaced repetition is a review method with increasing intervals.
            Planning sets goals and deadlines.
            This is a general statement without a named term.
            Feedback means guidance on current work.
            Feedback means a signal in a control system.
            Q: Which tools help organize a study plan?
            A: Calendars and written schedules.
            """;
        var source = new PracticePassage(3, "Methods", "Methods.pdf", 7, text, 1);
        var flashcards = OfflinePracticeGenerator.Generate([source], OfflinePracticeMode.Flashcard);
        Assert.Equal(flashcards, OfflinePracticeGenerator.Generate([source], OfflinePracticeMode.Flashcard));
        var card = Assert.Single(flashcards);
        Assert.Equal("Spaced repetition", card.Prompt);
        Assert.Equal(7, card.Source.Page);
        Assert.Contains(card.Excerpt, text);
        var cloze = Assert.Single(OfflinePracticeGenerator.Generate([source], OfflinePracticeMode.Cloze));
        Assert.Equal(cloze.Excerpt, cloze.Prompt.Replace("____", cloze.Answer, StringComparison.Ordinal));
        Assert.True(OfflinePracticeGenerator.IsCorrect(cloze.Answer, "  spaced   REPETITION "));
        Assert.False(OfflinePracticeGenerator.IsCorrect(cloze.Answer, "repetition"));
        Assert.False(OfflinePracticeGenerator.IsCorrect(cloze.Answer, ""));
        var questions = OfflinePracticeGenerator.Generate([source], OfflinePracticeMode.QuestionAnswer);
        Assert.Equal(3, questions.Count);
        Assert.Contains(questions, item => item.Prompt == "What does Planning set?" && item.Answer == "goals and deadlines");
        Assert.Contains(questions, item => item.Prompt == "Which tools help organize a study plan?");
        Assert.All(questions, item => Assert.Contains(item.Answer, item.Excerpt));
    }

    [Fact]
    public async Task OpensSampleThroughNormalPipelineAndReusesReviewedItemsAfterRestart()
    {
        long subjectId;
        long chapterId;
        long topicId;
        long editedId;
        string editedAnswer;
        using (var storage = OpenStorage())
        {
            var sample = await BundledStudySample.OpenAsync(storage.Repository);
            subjectId = sample.SubjectId;
            var chapters = storage.Repository.ListChapters(subjectId);
            Assert.Equal(2, chapters.Count);
            Assert.Equal(3, chapters.Sum(chapter => chapter.Topics.Count));
            var chapter = chapters[0];
            var topic = chapter.Topics[0];
            chapterId = chapter.Id;
            topicId = topic.Id;
            var scope = new PracticeScope(subjectId, chapterId, topicId);

            var practice = new OfflinePracticeViewModel(storage, operation => operation());
            await practice.OpenAsync(Assert.Single(storage.Repository.ListSubjects()), chapters, chapter, topic);
            var first = Assert.IsType<OfflinePracticeItem>(practice.Current);
            Assert.False(first.Reviewed);
            Assert.False(practice.Revealed);
            practice.RevealCommand.Execute(null);
            Assert.True(practice.Revealed);
            Assert.Equal(sample.MaterialId, Assert.Single(storage.Repository.ListMaterials(subjectId)).Id);
            Assert.Equal(DocumentImporter.SampleName, first.Filename);
            Assert.Equal(1, first.Page);

            Assert.NotEmpty(storage.Practice.Sources(scope));
            practice.ModeIndex = (int)OfflinePracticeMode.Cloze;
            await practice.SelectionLoad;
            Assert.False(practice.Revealed);
            practice.Response = Assert.IsType<OfflinePracticeItem>(practice.Current).Answer.ToUpperInvariant();
            practice.CheckAnswerCommand.Execute(null);
            Assert.Equal("Matches the source answer.", practice.Feedback);
            Assert.False(practice.Revealed);
            Assert.True(practice.CanNext);
            practice.RevealCommand.Execute(null);
            practice.NextCommand.Execute(null);
            Assert.Equal("Question 2 of 3", practice.Position);
            Assert.Empty(practice.Response);
            Assert.Empty(practice.Feedback);
            Assert.False(practice.Revealed);
            practice.ModeIndex = (int)OfflinePracticeMode.QuestionAnswer;
            await practice.SelectionLoad;
            Assert.Empty(practice.Response);
            practice.Response = "An ungraded response.";
            practice.RevealCommand.Execute(null);
            practice.SelfCheckCommand.Execute("recalled");
            Assert.Equal("Self-check: recalled.", practice.Feedback);
            var original = storage.Practice.List(subjectId, chapterId, topicId, OfflinePracticeMode.Flashcard).First();
            editedId = original.Id;
            editedAnswer = original.Answer.Split(' ', 2)[1];
            storage.Practice.Edit(subjectId, original, "Define the highlighted term", editedAnswer);
            Assert.Equal(0, storage.Practice.Generate(scope, OfflinePracticeMode.Flashcard).Saved);
            var chapterScope = new PracticeScope(subjectId, chapterId);
            storage.Practice.Generate(chapterScope, OfflinePracticeMode.Flashcard);
            Assert.Equal(0, storage.Practice.Generate(chapterScope, OfflinePracticeMode.Flashcard).Saved);

            var source = storage.Practice.Sources(scope).First();
            var draft = new PracticeDraft(OfflinePracticeMode.Flashcard, "Review the excerpt", original.Answer, source, original.Excerpt);
            storage.Practice.Add(scope, draft);
            Assert.Throws<ArgumentException>(() => storage.Practice.Add(scope, draft));
            Assert.Throws<ArgumentException>(() => storage.Practice.Add(scope, draft with { Answer = "unsupported fact" }));
        }

        using var reopened = OpenStorage();
        var items = reopened.Practice.List(subjectId, chapterId, topicId, OfflinePracticeMode.Flashcard);
        var edited = Assert.Single(items, item => item.Id == editedId);
        Assert.Equal("Define the highlighted term", edited.Prompt);
        Assert.Equal(editedAnswer, edited.Answer);
        Assert.True(edited.Reviewed);
        Assert.All(items, item => { Assert.Equal(chapterId, item.ChapterId); Assert.Equal(topicId, item.TopicId); });
        var manual = Assert.Single(items, item => item.Prompt == "Review the excerpt");
        reopened.Practice.Delete(subjectId, manual.Id);
        Assert.DoesNotContain(reopened.Practice.List(subjectId, chapterId, topicId, OfflinePracticeMode.Flashcard), item => item.Id == manual.Id);
        var material = Assert.Single(reopened.Repository.ListMaterials(subjectId));
        Assert.True(reopened.Repository.RemoveFromSubject(subjectId, material.Id));
        Assert.Empty(reopened.Practice.List(subjectId, null, null, OfflinePracticeMode.Flashcard));
    }

    [Fact]
    public async Task TopicSelectionLoadsSavedQuestionsAndDeletedDraftsStayDeleted()
    {
        long subjectId;
        long chapterId;
        long firstTopicId;
        long secondTopicId;
        using (var storage = OpenStorage())
        {
            subjectId = storage.Repository.SaveSubject(null, "Study methods", null);
            storage.Repository.AddMaterial(subjectId, DocumentImporter.FromPastedText("Methods", """
                Chapter 1: Review

                Topic 1: Definition

                Retrieval practice means recalling information without looking at notes.

                Topic 2: Introduction

                Looking ahead to the rest of the course.
                """));
            var subject = Assert.Single(storage.Repository.ListSubjects());
            var chapter = Assert.Single(storage.Repository.ListChapters(subjectId));
            chapterId = chapter.Id;
            firstTopicId = chapter.Topics[0].Id;
            secondTopicId = chapter.Topics[1].Id;

            var firstLoad = Task.Run(() => storage.Practice.LoadOrGenerate(subjectId, chapterId, firstTopicId, OfflinePracticeMode.Flashcard));
            var secondLoad = Task.Run(() => storage.Practice.LoadOrGenerate(subjectId, chapterId, firstTopicId, OfflinePracticeMode.Flashcard));
            var results = await Task.WhenAll(firstLoad, secondLoad);
            Assert.Equal(Assert.Single(results[0]).Id, Assert.Single(results[1]).Id);

            var practice = new OfflinePracticeViewModel(storage, operation => operation());
            await practice.OpenAsync(subject, [chapter], chapter, null);
            practice.Topic = Assert.Single(practice.TopicChoices, choice => choice.Id == firstTopicId);
            await practice.SelectionLoad;
            var item = Assert.IsType<OfflinePracticeItem>(practice.Current);
            practice.Response = "Unsubmitted response";
            practice.RevealCommand.Execute(null);
            practice.Topic = Assert.Single(practice.TopicChoices, choice => choice.Id == secondTopicId);
            await practice.SelectionLoad;
            Assert.Null(practice.Current);
            Assert.False(practice.Revealed);
            Assert.Empty(practice.Response);
            Assert.Contains("Try a different mode or topic", practice.EmptyMessage);

            practice.Topic = Assert.Single(practice.TopicChoices, choice => choice.Id == firstTopicId);
            await practice.SelectionLoad;
            Assert.Equal(item.Id, practice.Current?.Id);
            await practice.DeleteAsync(item);
            Assert.Null(practice.Current);
        }

        using var reopened = OpenStorage();
        Assert.Empty(reopened.Practice.LoadOrGenerate(subjectId, chapterId, firstTopicId, OfflinePracticeMode.Flashcard));
        Assert.Empty(reopened.Practice.LoadOrGenerate(subjectId, chapterId, secondTopicId, OfflinePracticeMode.Flashcard));
    }

    private StudyStorage OpenStorage() => StudyStorage.Open(Path.Combine(folder, "Library"), Path.Combine(folder, "Settings"));

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
