using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using ExamPilotAI.Services.Study;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.ViewModels;

public enum StudyScreen { Subjects, Edit, Workspace, Read, Topic, Paste, Url }

public sealed partial class StudyViewModel(StudyStorage storage, IReadOnlyList<Subject> subjects) : ObservableObject
{
    internal OfflinePracticeViewModel CreatePracticeWorkspace() => new(storage, operation => RunAsync(operation, showProgress: false));
    internal StudyStorage Library => storage;
    internal void ResetConfirmed() => storage.ResetConfirmed();
    internal PracticeCenterViewModel CreatePracticeCenter() => new(storage);

    [ObservableProperty] private IReadOnlyList<Subject> subjectList = subjects;
    [ObservableProperty] private IReadOnlyList<Material> materials = [];
    [ObservableProperty] private IReadOnlyList<Material> managedMaterials = [];
    [ObservableProperty] private IReadOnlyList<StudyChapter> chapters = [];
    [ObservableProperty] private IReadOnlyList<MaterialPage> pages = [];
    [ObservableProperty] private IReadOnlyList<SearchMatch> searchResults = [];
    [ObservableProperty] private StudyScreen screen;
    [ObservableProperty] private Subject? activeSubject;
    [ObservableProperty] private Material? activeMaterial;
    [ObservableProperty] private MaterialPage? activePage;
    [ObservableProperty] private string name = "";
    [ObservableProperty] private string remarks = "";
    [ObservableProperty] private string input = "";
    [ObservableProperty] private string searchQuery = "";
    [ObservableProperty] private string searchStatus = "";
    [ObservableProperty] private string status = "";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string folder = storage.Folder;
    [ObservableProperty] private string pendingImport = "";
    [ObservableProperty] private string storageStatus = "";
    [ObservableProperty] private string subjectFormTitle = "Add Subject";
    [ObservableProperty] private int workspaceTab;
    private string[] pendingFiles = [];
    private long? editingId;

    public void PrepareFiles(string[] files)
    {
        if (IsBusy || files.Length == 0)
            return;
        pendingFiles = files;
        PendingImport = $"Choose or add a subject for {files.Length} selected file(s).";
        Screen = StudyScreen.Subjects;
        Status = "";
    }

    [RelayCommand]
    private void ShowSubjects()
    {
        pendingFiles = [];
        PendingImport = "";
        Screen = StudyScreen.Subjects;
        Status = "";
    }

    [RelayCommand]
    private void EditSubject(Subject? subject)
    {
        editingId = subject?.Id;
        SubjectFormTitle = subject is null ? "Add Subject" : "Edit Subject";
        Name = subject?.Name ?? "";
        Remarks = subject?.Remarks ?? "";
        Status = "";
        Screen = StudyScreen.Edit;
    }

    [RelayCommand]
    private void CancelForm()
    {
        Status = "";
        Screen = Screen == StudyScreen.Edit && !editingId.HasValue
            ? StudyScreen.Subjects : StudyScreen.Workspace;
    }

    [RelayCommand]
    private Task SaveSubjectAsync() => RunAsync(async () =>
    {
        var savedName = Name;
        var savedRemarks = Remarks;
        var savedId = await Task.Run(() => storage.Repository.SaveSubject(editingId, savedName, savedRemarks));
        await RefreshSubjectsAsync();
        await LoadSubjectAsync(SubjectList.Single(subject => subject.Id == savedId));
        await ImportPendingFilesAsync();
    });

    [RelayCommand]
    private Task OpenSubjectAsync(Subject? subject) => subject is null ? Task.CompletedTask : RunAsync(async () =>
    {
        await LoadSubjectAsync(subject);
        await ImportPendingFilesAsync();
    });

    public Task DeleteConfirmedAsync(Subject subject) => RunAsync(async () =>
    {
        await Task.Run(() => storage.Repository.DeleteSubject(subject.Id));
        await RefreshSubjectsAsync();
        ActiveSubject = null;
        ActiveMaterial = null;
        ActivePage = null;
        ClearTopicReader();
        Materials = [];
        ManagedMaterials = [];
        Chapters = [];
        Pages = [];
        SearchResults = [];
        ShowSubjects();
        Status = "Subject deleted.";
    });

    [RelayCommand]
    private void ShowWorkspace()
    {
        ActiveMaterial = null;
        ActivePage = null;
        Pages = [];
        Status = "";
        Screen = StudyScreen.Workspace;
    }

    [RelayCommand]
    private void StartPaste()
    {
        Name = "";
        Input = "";
        Status = "";
        Screen = StudyScreen.Paste;
    }

    [RelayCommand]
    private void StartUrl()
    {
        Input = "";
        Status = "";
        Screen = StudyScreen.Url;
    }

    [RelayCommand]
    private Task ImportPasteAsync() => ImportInputAsync(false);

    [RelayCommand]
    private Task ImportUrlAsync() => ImportInputAsync(true);

    private Task ImportInputAsync(bool fromUrl) => RunAsync(async () =>
    {
        if (ActiveSubject is not Subject subject)
            return;
        var input = Input;
        var title = Name;
        var result = await Task.Run(async () =>
        {
            var document = fromUrl ? await new PublicUrlImporter().ImportAsync(input)
                : DocumentImporter.FromPastedText(title, input);
            return storage.Repository.AddMaterial(subject.Id, document);
        });
        await RefreshAfterImportAsync(subject.Id);
        Input = "";
        Name = "";
        Screen = StudyScreen.Workspace;
        Status = result.AlreadyExists ? "This material is already in the subject." : "Material imported.";
    });

    public Task ImportFilesAsync(string[] files) => RunAsync(() => ImportFilesCoreAsync(files));

    private async Task ImportPendingFilesAsync()
    {
        var files = pendingFiles;
        PendingImport = "";
        pendingFiles = [];
        if (files.Length > 0)
            await ImportFilesCoreAsync(files);
    }

    private async Task ImportFilesCoreAsync(string[] files)
    {
        if (ActiveSubject is not Subject subject)
            return;
        var imported = 0;
        var duplicate = 0;
        var failures = new List<string>();
        foreach (var file in files)
        {
            Status = $"Importing {Path.GetFileName(file)}…";
            try
            {
                var result = await Task.Run(async () =>
                    storage.Repository.AddMaterial(subject.Id, await DocumentImporter.FromFileAsync(file)));
                if (result.AlreadyExists)
                    duplicate++;
                else
                    imported++;
            }
            catch (Exception ex) when (IsExpected(ex))
            {
                failures.Add($"{Path.GetFileName(file)}: {DisplayError(ex)}");
            }
        }
        await RefreshAfterImportAsync(subject.Id);
        Status = string.Join(Environment.NewLine, new[] { $"Imported {imported}; duplicates {duplicate}; failed {failures.Count}." }
            .Concat(failures.Take(4)).Concat(failures.Count > 4 ? ["Additional files failed. Try importing them individually."] : []));
    }

    public Task TrySampleAsync() => RunAsync(async () =>
    {
        pendingFiles = [];
        PendingImport = "";
        var sample = await Task.Run(() => BundledStudySample.OpenAsync(storage.Repository));
        await RefreshSubjectsAsync();
        await LoadSubjectAsync(SubjectList.Single(subject => subject.Id == sample.SubjectId));
        if (!Materials.Any(material => material.Id == sample.MaterialId))
            Status = "The bundled sample was removed from this subject.";
    });

    public Task DownloadSampleAsync(string path) => RunAsync(async () =>
    {
        await Task.Run(() => BundledStudySample.ExportAsync(path));
        Status = "Sample PDF saved.";
    });

    public Task RenameChapterAsync(long id, string title) =>
        EditOutlineAsync(() => storage.Repository.RenameChapter(id, title));

    public Task RenameTopicAsync(long id, string title) =>
        EditOutlineAsync(() => storage.Repository.RenameTopic(id, title));

    public Task AddTopicAsync(long chapterId, string title, long? sourceId, StudySourceSpan? span) =>
        EditOutlineAsync(() => storage.Repository.AddTopic(chapterId, title, span is { } selected ? [selected] : [], sourceId));

    public Task AddChapterAsync(string title) =>
        EditOutlineAsync(() => storage.Repository.AddChapter(ActiveSubject!.Id, title));

    public Task DeleteChapterAsync(long chapterId) =>
        EditOutlineAsync(() => storage.Repository.DeleteChapter(ActiveSubject!.Id, chapterId));

    public Task DeleteTopicAsync(long topicId) =>
        EditOutlineAsync(() => storage.Repository.DeleteTopic(ActiveSubject!.Id, topicId));

    public Task RemoveMaterialAsync(Material material, bool deleteCopy, bool confirmed) => RunAsync(async () =>
    {
        if (ActiveSubject is not { } subject || !confirmed)
            return;
        if (LearningIsBusy?.Invoke() == true)
        {
            Status = "Wait for the current AI Learning activity to finish before removing material.";
            return;
        }

        await PersistTopicNoteAsync();
        var changed = await Task.Run(() => deleteCopy
            ? storage.Repository.DeleteStoredCopy(subject.Id, material.Id, confirmed)
            : storage.Repository.RemoveFromSubject(subject.Id, material.Id));
        await RefreshAfterImportAsync(subject.Id);
        ClearTopicReader();
        Status = !changed ? "The requested change was already applied."
            : deleteCopy ? "The stored copy was deleted." : "Material removed from active study.";
    });

    public async Task<IReadOnlyList<MaterialPage>> ReadOutlinePagesAsync(long materialId)
    {
        IReadOnlyList<MaterialPage> pages = [];
        await RunAsync(async () => pages = await Task.Run(() => storage.Repository.ReadPages(materialId)));
        return pages;
    }

    private Task EditOutlineAsync(Action update) => RunAsync(async () =>
    {
        if (ActiveSubject is not { } subject)
            return;
        await PersistTopicNoteAsync();
        await Task.Run(update);
        Chapters = await Task.Run(() => storage.Repository.ListChapters(subject.Id));
        ClearTopicReader();
        await RefreshSubjectsAsync();
        Status = "Outline saved.";
    });

    [RelayCommand]
    private Task ReadAsync(Material? material) => material is null ? Task.CompletedTask
        : RunAsync(() => ReadMaterialAsync(material, null));

    [RelayCommand]
    private Task OpenSearchMatchAsync(SearchMatch? match) => match is null ? Task.CompletedTask
        : RunAsync(() => ReadMaterialAsync(Materials.Single(material => material.Id == match.MaterialId), match.PageNumber));

    private async Task ReadMaterialAsync(Material material, int? page)
    {
        Pages = await Task.Run(() => storage.Repository.ReadPages(material.Id));
        ActiveMaterial = material;
        ActivePage = Pages.FirstOrDefault(item => page.HasValue && item.PageNumber == page) ?? Pages.FirstOrDefault();
        Screen = StudyScreen.Read;
    }

    [RelayCommand]
    private Task SearchAsync() => RunAsync(async () =>
    {
        if (ActiveSubject is not Subject subject)
            return;
        var query = SearchQuery.Trim();
        SearchResults = await Task.Run(() => storage.Repository.Search(subject.Id, query));
        SearchStatus = query.Length > 0 && SearchResults.Count == 0 ? "No matching passages in this subject." : "";
    });

    partial void OnSearchQueryChanged(string value)
    {
        SearchResults = [];
        SearchStatus = "";
    }

    internal Func<bool>? LearningIsBusy { get; set; }
    internal Func<bool>? ScoredPracticeIsBusy { get; set; }

    public Task ChangeFolderAsync(string newFolder) => RunAsync(async () =>
    {
        if (ScoredPracticeIsBusy?.Invoke() == true)
        {
            StorageStatus = "Wait for practice to finish saving before moving the library.";
            return;
        }
        if (LearningIsBusy?.Invoke() == true)
        {
            StorageStatus = "Wait for the learning workspace to finish before changing storage.";
            return;
        }
        await PersistTopicNoteAsync();
        await Task.Run(() => storage.MigrateTo(newFolder));
        Folder = storage.Folder;
        StorageStatus = "Storage location verified. The previous copy was preserved.";
    }, storageAction: true);

    [RelayCommand]
    private void OpenFolder()
    {
        try
        {
            Process.Start(new ProcessStartInfo(Folder) { UseShellExecute = true, Verb = "open" });
        }
        catch (Win32Exception)
        {
            StorageStatus = "Could not open the storage folder in File Explorer.";
        }
    }

    private async Task RefreshSubjectsAsync() =>
        SubjectList = await Task.Run(() => storage.Repository.ListSubjects());

    private async Task LoadSubjectAsync(Subject subject)
    {
        await PersistTopicNoteAsync();
        await RefreshStructureAsync(subject.Id);
        ClearTopicReader();
        ActiveSubject = subject;
        SearchQuery = "";
        SearchResults = [];
        SearchStatus = "";
        WorkspaceTab = 0;
        ShowWorkspace();
    }

    private async Task RefreshAfterImportAsync(long id)
    {
        await RefreshSubjectsAsync();
        ActiveSubject = SubjectList.Single(subject => subject.Id == id);
        await RefreshStructureAsync(id);
        SearchResults = [];
        SearchStatus = "";
    }

    private async Task RefreshStructureAsync(long id)
    {
        var combined = await Task.Run(() => (storage.Repository.ListMaterials(id, includeRemoved: true), storage.Repository.ListChapters(id)));
        ManagedMaterials = combined.Item1;
        Materials = ManagedMaterials.Where(material => !material.IsRemoved).ToArray();
        Chapters = combined.Item2;
    }

    private async Task RunAsync(Func<Task> action, bool storageAction = false, bool showProgress = true)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        if (storageAction)
            StorageStatus = "Copying and verifying the library…";
        else
            Status = showProgress ? "Working…" : "";
        try
        {
            await action();
            if (Status == "Working…")
                Status = "";
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            if (storageAction)
                StorageStatus = DisplayError(ex);
            else
                Status = DisplayError(ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static bool IsExpected(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException
        or ArgumentException or InvalidOperationException or SqliteException or HttpRequestException
        or FormatException or OperationCanceledException or NotSupportedException;

    private static string DisplayError(Exception error) => error switch
    {
        OperationCanceledException => "The site took too long to respond. Try again later.",
        HttpRequestException { InnerException: HttpRequestException blocked } => blocked.Message,
        HttpRequestException => "The site could not be reached over a public connection.",
        SqliteException => "The study database could not complete the operation. Try again.",
        _ => error.Message
    };
}
