using System.IO;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.ViewModels;
using ExamPilotAI.Views;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class StudyReaderTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("ExamPilotReader-").FullName;

    [Fact]
    public void ParagraphDisplayReflowsLikelyPdfWrapsAndRetainsStructuralBreaksAndSource()
    {
        const string text = "Planning establishes priority objectives,\r\nsets deadlines and clarifies ownership.\r\n\r\nKey terms:\r\n1. A numbered item with a longer first line\r\nand a continuation\r\n2. Another item\r\n\r\nStructured heading\r\n  indented content";
        var pdf = new StudySourceText("Planning.pdf", 4, text);
        var paragraphs = StudyParagraphsConverter.Format(pdf);
        Assert.Equal(3, paragraphs.Count);
        Assert.Equal("Planning establishes priority objectives, sets deadlines and clarifies ownership.", paragraphs[0]);
        Assert.Contains("line\nand a continuation\n2.", paragraphs[1]);
        Assert.Equal("Structured heading\n  indented content", paragraphs[2]);
        Assert.Equal("Planning.pdf · Page 4", pdf.Label);
        Assert.Equal(text, pdf.Text);

        var pasted = StudyParagraphsConverter.Format(new StudySourceText("Pasted material", null, text));
        Assert.Contains("objectives,\nsets deadlines", pasted[0]);

        const string consecutive = "Planning establishes objectives.\nOrganizing assigns responsibilities.";
        Assert.Equal(["Planning establishes objectives.", "Organizing assigns responsibilities."],
            StudyParagraphsConverter.Format(new StudySourceText("Planning.pdf", 5, consecutive)));
        Assert.Equal([consecutive], StudyParagraphsConverter.Format(new StudySourceText("Notes", null, consecutive)));
    }

    [Fact]
    public async Task ReadsTopicsInOutlineOrderAndRestoresEditedNotesAfterReopening()
    {
        using (var storage = OpenStorage())
        {
            var subjectId = storage.Repository.SaveSubject(null, "Learning", "A study plan");
            storage.Repository.AddMaterial(subjectId, DocumentImporter.FromPastedText("Source",
                "Chapter 1: First\n\nTopic 1: Alpha\n\nFirst passage.\n\nTopic 2: Beta\n\nSecond passage.\n\nChapter 2: Second\n\nTopic 1: Gamma\n\nThird passage."));
            var study = await OpenSubjectAsync(storage);
            Assert.Equal(2, study.ActiveSubject?.ChapterCount);

            await study.StudyChapterCommand.ExecuteAsync(study.Chapters[0]);
            Assert.Equal(StudyScreen.Topic, study.Screen);
            Assert.Equal("Alpha", study.ReadingTopic?.Title);
            Assert.False(study.CanReadPreviousTopic);
            Assert.Equal("First passage.", Assert.Single(study.TopicContent).Text);
            study.NoteDraft = "Remember the first passage.";
            await study.NextTopicCommand.ExecuteAsync(null);
            Assert.Equal("Beta", study.ReadingTopic?.Title);
            Assert.Empty(study.NoteDraft);

            await study.NextTopicCommand.ExecuteAsync(null);
            Assert.Equal("Second", study.ReadingChapter?.Title);
            Assert.Equal("Gamma", study.ReadingTopic?.Title);
            Assert.False(study.CanReadNextTopic);
            await study.NextTopicCommand.ExecuteAsync(null);
            Assert.Equal("Gamma", study.ReadingTopic?.Title);
            await study.PreviousTopicCommand.ExecuteAsync(null);
            Assert.Equal("Beta", study.ReadingTopic?.Title);
            await study.PreviousTopicCommand.ExecuteAsync(null);
            Assert.Equal("Remember the first passage.", study.NoteDraft);
            study.NoteDraft = "Revised personal note.";
            await study.SaveTopicNoteCommand.ExecuteAsync(null);
            Assert.False(study.HasUnsavedNote);
            await study.ReturnFromTopicCommand.ExecuteAsync(null);
            Assert.Equal(StudyScreen.Workspace, study.Screen);
        }

        using var reopened = OpenStorage();
        var restored = await OpenSubjectAsync(reopened);
        await restored.StudyTopicCommand.ExecuteAsync(restored.Chapters[0].Topics[0]);
        Assert.Equal("Revised personal note.", restored.NoteDraft);
    }

    [Fact]
    public async Task EditsManualOutlineAndManagesMaterialsWithConfirmation()
    {
        using var storage = OpenStorage();
        var subjectId = storage.Repository.SaveSubject(null, "Manual outline", null);
        var study = await OpenSubjectAsync(storage);
        await study.AddChapterAsync("Independent");
        var manual = Assert.Single(study.Chapters);
        Assert.Null(manual.MaterialId);
        await study.AddTopicAsync(manual.Id, "Title only", null, null);
        var titleOnly = Assert.Single(Assert.Single(study.Chapters).Topics);
        await study.RenameChapterAsync(manual.Id, "Edited chapter");
        await study.RenameTopicAsync(titleOnly.Id, "Edited topic");
        Assert.Equal("Chapter 1 · Edited chapter", Assert.Single(study.Chapters).Heading);
        Assert.Equal("Topic 1 · Edited topic", Assert.Single(study.Chapters[0].Topics).Heading);

        var materialId = storage.Repository.AddMaterial(subjectId,
            DocumentImporter.FromPastedText("Source", "Study passage.")).MaterialId;
        await study.OpenSubjectCommand.ExecuteAsync(Assert.Single(storage.Repository.ListSubjects()));
        var material = Assert.Single(study.Materials);
        await study.AddTopicAsync(manual.Id, "Linked", materialId, new StudySourceSpan(0, 0, 14));
        var added = study.Chapters.Single(item => item.Id == manual.Id).Topics[1];
        Assert.Equal("Study passage.", Assert.Single(storage.Repository.ReadTopic(added.Id)).Text);

        await study.DeleteTopicAsync(titleOnly.Id);
        Assert.Equal("Topic 1 · Linked", Assert.Single(study.Chapters.Single(item => item.Id == manual.Id).Topics).Heading);
        await study.DeleteChapterAsync(manual.Id);
        Assert.Single(study.Chapters);
        Assert.Equal("Study passage.", Assert.Single(storage.Repository.ReadPages(materialId)).Text);

        await study.RemoveMaterialAsync(material, deleteCopy: false, confirmed: false);
        Assert.Single(study.Materials);
        await study.RemoveMaterialAsync(material, deleteCopy: false, confirmed: true);
        Assert.Empty(study.Materials);
        Assert.Empty(study.Chapters);
        var removed = Assert.Single(study.ManagedMaterials);
        Assert.True(removed.IsRemoved);
        Assert.True(removed.HasStoredCopy);
        await study.RemoveMaterialAsync(removed, deleteCopy: true, confirmed: true);
        Assert.False(Assert.Single(study.ManagedMaterials).HasStoredCopy);
    }

    private StudyStorage OpenStorage() => StudyStorage.Open(Path.Combine(folder, "Library"), Path.Combine(folder, "Settings"));

    private static async Task<StudyViewModel> OpenSubjectAsync(StudyStorage storage)
    {
        var subjects = storage.Repository.ListSubjects();
        var study = new StudyViewModel(storage, subjects);
        await study.OpenSubjectCommand.ExecuteAsync(Assert.Single(subjects));
        return study;
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
