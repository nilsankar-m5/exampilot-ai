namespace ExamPilotAI.Models;

public sealed record Subject(long Id, string Name, string Remarks, int MaterialCount, int ChapterCount = 0)
{
    public string MaterialCountLabel => MaterialCount == 1 ? "1 material" : $"{MaterialCount} materials";
    public string ChapterCountLabel => ChapterCount == 1 ? "1 chapter" : $"{ChapterCount} chapters";
}

public sealed record Material(long Id, string Name, string Kind, string? SourceUrl,
    bool IsLegacySample = false, bool IsRemoved = false, bool IsCopyDeleted = false)
{
    public string DisplayName => IsLegacySample ? $"Legacy sample · {Name}" : Name;
    public string StorageLabel => IsCopyDeleted ? "Stored copy deleted" : IsRemoved ? "Removed from subject" : Kind;
    public bool IsActive => !IsRemoved;
    public bool HasStoredCopy => !IsCopyDeleted;
}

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
