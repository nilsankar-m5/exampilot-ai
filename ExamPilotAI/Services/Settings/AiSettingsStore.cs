using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using ExamPilotAI.Services.AI;

namespace ExamPilotAI.Services.Settings;

public sealed class AiSettingsStore(string settingsPath)
{
    private sealed record Profile(string Endpoint, string Model, string? ProtectedKey);
    private sealed record Settings(AiProviderKind Provider, Dictionary<AiProviderKind, Profile> Profiles);

    public static AiSettingsStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ExamPilot AI", "ai-settings.json"));

    public AiProviderKind ReadProvider() => Load().Provider;

    public (string Endpoint, string Model)? ReadProfile(AiProviderKind kind) =>
        Load().Profiles.TryGetValue(kind, out var profile) ? (profile.Endpoint, profile.Model) : null;

    public bool HasKey(AiProviderKind kind, Uri endpoint) =>
        Load().Profiles.TryGetValue(kind, out var profile) && profile.Endpoint == endpoint.AbsoluteUri &&
        profile.ProtectedKey is not null;

    public string? ReadKey(AiProviderKind kind, Uri endpoint)
    {
        if (!Load().Profiles.TryGetValue(kind, out var profile) || profile.Endpoint != endpoint.AbsoluteUri ||
            profile.ProtectedKey is not { } protectedKey)
            return null;
        var clear = ProtectedData.Unprotect(Convert.FromBase64String(protectedKey), null, DataProtectionScope.CurrentUser);
        try { return Encoding.UTF8.GetString(clear); }
        finally { CryptographicOperations.ZeroMemory(clear); }
    }

    public void SaveValidated(AiProviderKind kind, Uri endpoint, string model, string? key)
    {
        var settings = Load();
        string? protectedKey = null;
        if (!string.IsNullOrEmpty(key))
        {
            var clear = Encoding.UTF8.GetBytes(key);
            try { protectedKey = Convert.ToBase64String(ProtectedData.Protect(clear, null, DataProtectionScope.CurrentUser)); }
            finally { CryptographicOperations.ZeroMemory(clear); }
        }
        else if (settings.Profiles.TryGetValue(kind, out var previous) && previous.Endpoint == endpoint.AbsoluteUri)
        {
            protectedKey = previous.ProtectedKey;
        }

        settings.Profiles[kind] = new(endpoint.AbsoluteUri, model, protectedKey);
        Save(settings with { Provider = kind });
    }

    public void ResetKey(AiProviderKind kind)
    {
        var settings = Load();
        if (settings.Profiles.TryGetValue(kind, out var profile) && profile.ProtectedKey is not null)
        {
            settings.Profiles[kind] = profile with { ProtectedKey = null };
            Save(settings);
        }
    }

    private Settings Load()
    {
        try
        {
            using var file = File.OpenRead(settingsPath);
            if (file.Length > 256 * 1024)
                throw new InvalidDataException("AI settings exceed the expected size.");
            var settings = JsonSerializer.Deserialize<Settings>(file);
            if (settings?.Profiles is null)
                throw new InvalidDataException("AI settings could not be read.");
            return settings;
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(AiProviderKind.Ollama, []);
        }
    }

    private void Save(Settings settings)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(settingsPath)!);
        var temporary = settingsPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var file = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                JsonSerializer.Serialize(file, settings);
                file.Flush(flushToDisk: true);
            }
            File.Move(temporary, settingsPath, overwrite: true);
        }
        finally
        {
            try { File.Delete(temporary); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
