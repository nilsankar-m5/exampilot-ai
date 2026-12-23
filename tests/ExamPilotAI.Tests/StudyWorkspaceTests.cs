using System.IO;
using ExamPilotAI.Data;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.ViewModels;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Writer;
using Xunit;

namespace ExamPilotAI.Tests;

public sealed class StudyWorkspaceTests : IDisposable
{
    private readonly DirectoryInfo temp = Directory.CreateTempSubdirectory("ExamPilotWorkspace-");
    private string Library => Path.Combine(temp.FullName, "Library");
    private string Settings => Path.Combine(temp.FullName, "Settings");

    [Fact]
    public async Task ReopeningPreservesEditsAndMaterialsAndDeletingSubjectLeavesOriginalFile()
    {
        var path = Path.Combine(temp.FullName, "External.txt");
        const string text = "Ratios compare two quantities.";
        await File.WriteAllTextAsync(path, text, TestContext.Current.CancellationToken);
        var document = await DocumentImporter.FromFileAsync(path);
        long id;
        long materialId;
        using (var storage = StudyStorage.Open(Library, Settings))
        {
            var repo = storage.Repository;
            Assert.Throws<ArgumentException>(() => repo.SaveSubject(null, "  ", null));
            id = repo.SaveSubject(null, " Maths ", null);
            repo.SaveSubject(id, "Mathematics", "Exam preparation");
            materialId = repo.AddMaterial(id, document).MaterialId;
            Assert.True(repo.AddMaterial(id, document).AlreadyExists);
            repo.AddMaterial(id, DocumentImporter.FromPastedText("Percentages", "Divide by a hundred."));
            var another = repo.SaveSubject(null, "Other", null);
            Assert.False(repo.AddMaterial(another, document).AlreadyExists);
            Assert.Single(repo.Search(id, "\"ratios\" OR \")"));
        }

        using var reopened = StudyStorage.Open(Library, Settings);
        var subject = Assert.Single(reopened.Repository.ListSubjects(), subject => subject.Id == id);
        Assert.Equal("Mathematics", subject.Name);
        Assert.Equal("Exam preparation", subject.Remarks);
        Assert.Equal(2, subject.MaterialCount);
        Assert.Equal(text, Assert.Single(reopened.Repository.ReadPages(materialId)).Text);
        reopened.Repository.DeleteSubject(id);
        Assert.Empty(reopened.Repository.ListMaterials(id));
        Assert.Empty(reopened.Repository.ReadPages(materialId));
        Assert.Empty(reopened.Repository.Search(id, "ratios"));
        Assert.Equal(text, await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task BundledPdfHasPageReferencesAndManagedCopySurvivesMigration()
    {
        var newFolder = Path.Combine(temp.FullName, "Migrated");
        await using var stream = DocumentImporter.OpenSample();
        var bytes = await DocumentImporter.ReadLimitedAsync(stream, DocumentImporter.MaxPdfBytes, TestContext.Current.CancellationToken);
        var pdf = DocumentImporter.FromPdf(DocumentImporter.SampleName, bytes);
        Assert.Equal(new int?[] { 1, 2 }, pdf.Pages.Select(page => page.PageNumber));
        Assert.Contains("Successive Changes", pdf.Pages[1].Text);

        long id;
        long materialId;
        using (var storage = StudyStorage.Open(Library, Settings))
        {
            id = storage.Repository.SaveSubject(null, "Test", null);
            materialId = storage.Repository.AddMaterial(id, pdf).MaterialId;
            storage.MigrateTo(newFolder);
            Assert.Equal(newFolder, storage.Folder);
            Assert.Throws<IOException>(() => storage.MigrateTo(Library));
        }

        var original = Path.Combine(Library, "Data", "exampilot.db");
        Assert.True(File.Exists(original));
        using var migrated = StudyStorage.Open(Library, Settings);
        Assert.Equal(newFolder, migrated.Folder);
        Assert.Equal(2, migrated.Repository.ReadPages(materialId).Count);
        Assert.Contains(migrated.Repository.Search(id, "successive"), match => match.PageNumber == 2);
        using var connection = new StudyDatabase(Path.Combine(newFolder, "Data", "exampilot.db")).OpenConnection();
        using var select = connection.CreateCommand();
        select.CommandText = "SELECT managed_copy FROM materials;";
        Assert.Equal(bytes, Assert.IsType<byte[]>(select.ExecuteScalar()));
    }

    [Fact]
    public async Task InvalidFilesAndEmptyTextAreRejected()
    {
        var path = Path.Combine(temp.FullName, "Invalid.pdf");
        await File.WriteAllTextAsync(path, "not a real PDF", TestContext.Current.CancellationToken);
        await Assert.ThrowsAsync<InvalidDataException>(() => DocumentImporter.FromFileAsync(path));
        Assert.Throws<InvalidDataException>(() => DocumentImporter.FromPastedText("Empty", " \n "));
        Assert.Throws<InvalidDataException>(() => DocumentImporter.FromPdf("Large.pdf", new byte[DocumentImporter.MaxPdfBytes + 1]));
        var builder = new PdfDocumentBuilder();
        builder.AddPage(PageSize.A4);
        var noText = Assert.Throws<InvalidDataException>(() => DocumentImporter.FromPdf("Blank.pdf", builder.Build()));
        Assert.Contains("no extractable text", noText.Message);
        Assert.Equal("not a real PDF", await File.ReadAllTextAsync(path, TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task SampleExportPreservesAnyExistingDestination()
    {
        using var storage = StudyStorage.Open(Library, Settings);
        var study = new StudyViewModel(storage, []);
        var occupied = Path.Combine(temp.FullName, "Existing.pdf");
        await File.WriteAllTextAsync(occupied, "Existing content", TestContext.Current.CancellationToken);
        await study.DownloadSampleAsync(occupied);
        Assert.Equal("Existing content", await File.ReadAllTextAsync(occupied, TestContext.Current.CancellationToken));

        var target = Path.Combine(temp.FullName, "Sample.pdf");
        await study.DownloadSampleAsync(target);
        using var sample = DocumentImporter.OpenSample();
        var expected = await DocumentImporter.ReadLimitedAsync(sample, DocumentImporter.MaxPdfBytes, TestContext.Current.CancellationToken);
        Assert.Equal(expected, await File.ReadAllBytesAsync(target, TestContext.Current.CancellationToken));
    }

    public void Dispose() => temp.Delete(recursive: true);
}
