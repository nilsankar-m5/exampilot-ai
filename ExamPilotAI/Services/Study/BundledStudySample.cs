using System.IO;
using ExamPilotAI.Data.Repositories;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;

namespace ExamPilotAI.Services.Study;

public static class BundledStudySample
{
    internal const string Key = "exampilot.study-sample";
    internal const int Version = 2;
    internal const string LegacyName = "Sample Study";
    internal const string LegacyRemarks = "Original ExamPilot AI study material.";
    internal const string LegacyDigest = "9656EC620313357CDC9E0607C8F5EF33569377857B29BFCB7C939E52C2B2A23E";

    public static async Task<SampleStudy> OpenAsync(StudyRepository repository)
    {
        if (repository.FindBundledSample(Key, Version) is { } existing)
            return existing;

        using var stream = DocumentImporter.OpenSample();
        var bytes = await DocumentImporter.ReadLimitedAsync(stream, DocumentImporter.MaxPdfBytes).ConfigureAwait(false);
        var material = DocumentImporter.FromPdf(DocumentImporter.SampleName, bytes);
        return repository.InstallBundledSample(Key, Version, material);
    }

    public static async Task ExportAsync(string path)
    {
        using var sample = DocumentImporter.OpenSample();
        var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".exampilot-sample-{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                FileShare.None, 81920, useAsync: true))
            {
                await sample.CopyToAsync(output).ConfigureAwait(false);
            }
            File.Move(temporary, path);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
