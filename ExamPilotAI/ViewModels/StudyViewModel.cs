using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Models;
using ExamPilotAI.Services.Documents;
using ExamPilotAI.Services.Settings;
using Microsoft.Data.Sqlite;

namespace ExamPilotAI.ViewModels;

public enum StudyScreen { Subjects, Edit, Workspace, Read, Paste, Url }

public sealed partial class StudyViewModel(StudyStorage storage, IReadOnlyList<Subject> subjects) : ObservableObject
{
    [ObservableProperty] private IReadOnlyList<Subject> subjectList = subjects;
    [ObservableProperty] private IReadOnlyList<Material> materials = [];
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
    [ObservableProperty] private string status = "";
    [ObservableProperty] private bool isBusy;
    [ObservableProperty] private string folder = storage.Folder;
    [ObservableProperty] private string pendingImport = "";
    [ObservableProperty] private string storageStatus = "";
    [ObservableProperty] private string subjectFormTitle = "Add Subject";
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
        Materials = [];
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
        var existing = SubjectList.FirstOrDefault(subject => subject.Name == "Sample Study")?.Id;
        var sample = await Task.Run(async () =>
        {
            using var stream = DocumentImporter.OpenSample();
            var bytes = await DocumentImporter.ReadLimitedAsync(stream, DocumentImporter.MaxPdfBytes);
            var document = DocumentImporter.FromPdf(DocumentImporter.SampleName, bytes);
            var id = existing ?? storage.Repository.SaveSubject(null, "Sample Study", "Original ExamPilot AI study material.");
            return (SubjectId: id, Result: storage.Repository.AddMaterial(id, document));
        });
        await RefreshSubjectsAsync();
        await LoadSubjectAsync(SubjectList.Single(subject => subject.Id == sample.SubjectId));
        await ReadMaterialAsync(Materials.Single(material => material.Id == sample.Result.MaterialId), null);
    });

    public Task DownloadSampleAsync(string path) => RunAsync(async () =>
    {
        await Task.Run(async () =>
        {
            using var sample = DocumentImporter.OpenSample();
            var temporary = Path.Combine(Path.GetDirectoryName(path)!, $".exampilot-sample-{Guid.NewGuid():N}.tmp");
            try
            {
                await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write,
                    FileShare.None, 81920, useAsync: true))
                {
                    await sample.CopyToAsync(output);
                }
                File.Move(temporary, path);
            }
            finally
            {
                try { File.Delete(temporary); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        });
        Status = "Sample PDF saved.";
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
        if (query.Length > 0 && SearchResults.Count == 0)
            Status = "No matching passages in this subject.";
    });

    public Task ChangeFolderAsync(string newFolder) => RunAsync(async () =>
    {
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
        Materials = await Task.Run(() => storage.Repository.ListMaterials(subject.Id));
        ActiveSubject = subject;
        SearchQuery = "";
        SearchResults = [];
        ShowWorkspace();
    }

    private async Task RefreshAfterImportAsync(long id)
    {
        await RefreshSubjectsAsync();
        ActiveSubject = SubjectList.Single(subject => subject.Id == id);
        Materials = await Task.Run(() => storage.Repository.ListMaterials(id));
        SearchResults = [];
    }

    private async Task RunAsync(Func<Task> action, bool storageAction = false)
    {
        if (IsBusy)
            return;
        IsBusy = true;
        if (storageAction)
            StorageStatus = "Copying and verifying the library…";
        else
            Status = "Working…";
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
