namespace ExamPilotAI.Models;

public sealed record Subject(long Id, string Name, string Remarks, int MaterialCount)
{
    public string MaterialCountLabel => MaterialCount == 1 ? "1 material" : $"{MaterialCount} materials";
}

public sealed record Material(long Id, string Name, string Kind, string? SourceUrl);

public sealed record MaterialPage(int? PageNumber, string Text)
{
    public string Heading => PageNumber is int page ? $"Page {page}" : "Document text";
    public string ReadableText => Text.Length == 0 ? "No extractable text on this page." : Text;
}

public sealed record ImportedMaterial(
    string Name, string Kind, string? SourceUrl, byte[] ManagedCopy, IReadOnlyList<MaterialPage> Pages);

public sealed record ImportResult(long MaterialId, bool AlreadyExists);

public sealed record SearchMatch(long ChunkId, long MaterialId, string Name, int? PageNumber, string Text)
{
    public string Heading => PageNumber is int page ? $"{Name} · Page {page}" : Name;
}
