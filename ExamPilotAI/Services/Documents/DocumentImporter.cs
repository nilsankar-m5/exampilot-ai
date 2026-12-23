using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using ExamPilotAI.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace ExamPilotAI.Services.Documents;

public static partial class DocumentImporter
{
    public const int MaxPdfBytes = 25 * 1024 * 1024;
    public const int MaxTextBytes = 2 * 1024 * 1024;
    private const int MaxPdfPages = 300;
    private const int MaxExtractedCharacters = 2_000_000;
    public const string SampleName = "SampleStudyMaterial.pdf";

    public static Stream OpenSample() =>
        typeof(DocumentImporter).Assembly.GetManifestResourceStream("ExamPilotAI.SampleStudyMaterial.pdf")
        ?? throw new IOException("The bundled sample PDF is unavailable.");

    public static async Task<ImportedMaterial> FromFileAsync(string path)
    {
        var extension = Path.GetExtension(path);
        var isPdf = extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase);
        if (!isPdf && !extension.Equals(".txt", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Choose a PDF or plain-text (.txt) file.");

        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, useAsync: true);
        var limit = isPdf ? MaxPdfBytes : MaxTextBytes;
        if (input.Length > limit)
            throw SizeError(limit);
        var bytes = await ReadLimitedAsync(input, limit).ConfigureAwait(false);
        var name = Path.GetFileName(path);
        return isPdf ? FromPdf(name, bytes) : FromText(name, "Text file", null, bytes, Decode(bytes));
    }

    public static ImportedMaterial FromPdf(string name, byte[] bytes)
    {
        if (bytes.Length > MaxPdfBytes)
            throw SizeError(MaxPdfBytes);
        if (bytes.AsSpan(0, Math.Min(1024, bytes.Length)).IndexOf("%PDF-"u8) < 0)
            throw new InvalidDataException("The file does not have a valid PDF header.");

        var pages = new List<MaterialPage>();
        try
        {
            using var pdf = PdfDocument.Open(bytes);
            if (pdf.NumberOfPages > MaxPdfPages)
                throw new InvalidDataException("PDFs can contain at most 300 pages.");

            var characters = 0;
            foreach (var page in pdf.GetPages())
            {
                var text = Normalize(ContentOrderTextExtractor.GetText(page));
                characters += text.Length;
                if (characters > MaxExtractedCharacters)
                    throw new InvalidDataException("The PDF contains too much extracted text. Split it into smaller files.");
                pages.Add(new(page.Number, text));
            }
        }
        catch (Exception ex) when (ex is not (InvalidDataException or OutOfMemoryException or OperationCanceledException))
        {
            throw new InvalidDataException("The PDF could not be read. Check that it opens and is not password-protected.", ex);
        }

        if (pages.All(page => page.Text.Length == 0))
            throw new InvalidDataException("This PDF has no extractable text. Scanned pages require OCR before importing.");
        return new(name, "PDF", null, bytes, pages);
    }

    public static ImportedMaterial FromPastedText(string name, string text)
    {
        if (Encoding.UTF8.GetByteCount(text) > MaxTextBytes)
            throw SizeError(MaxTextBytes);
        return FromText(name, "Pasted text", null, Encoding.UTF8.GetBytes(text), text);
    }

    internal static ImportedMaterial FromText(string name, string kind, string? url, byte[] bytes, string text)
    {
        text = Normalize(text);
        if (text.Length == 0 || text.Contains('\0'))
            throw new InvalidDataException("No readable plain text was found.");
        if (text.Length > MaxExtractedCharacters)
            throw new InvalidDataException("The document contains too much text. Split it into smaller documents.");
        return new(name.Trim().Length == 0 ? "Study notes" : name.Trim(), kind, url, bytes, [new(null, text)]);
    }

    internal static string Decode(byte[] bytes, Encoding? encoding = null)
    {
        using var stream = new MemoryStream(bytes, writable: false);
        using var reader = new StreamReader(stream, encoding ?? new UTF8Encoding(false, true), detectEncodingFromByteOrderMarks: true);
        try
        {
            return reader.ReadToEnd();
        }
        catch (DecoderFallbackException ex)
        {
            throw new InvalidDataException("The text encoding could not be read. Save the file as UTF-8 and try again.", ex);
        }
    }

    internal static async Task<byte[]> ReadLimitedAsync(Stream stream, int limit, CancellationToken cancellationToken = default)
    {
        using var output = new MemoryStream();
        var buffer = new byte[81920];
        int count;
        while ((count = await stream.ReadAsync(buffer, cancellationToken).ConfigureAwait(false)) != 0)
        {
            if (output.Length + count > limit)
                throw SizeError(limit);
            output.Write(buffer, 0, count);
        }
        return output.ToArray();
    }

    private static InvalidDataException SizeError(int limit) =>
        new($"This import is larger than the {limit / (1024 * 1024)} MB limit.");

    private static string Normalize(string text) =>
        LineWhitespace().Replace(text.ReplaceLineEndings("\n"), " ").Trim();

    [GeneratedRegex(@"[^\S\n]+", RegexOptions.NonBacktracking)]
    private static partial Regex LineWhitespace();
}
