using System.IO;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using ExamPilotAI.Services.AI;
using ExamPilotAI.Services.Settings;

namespace ExamPilotAI.ViewModels;

public enum AiConnectionState { Disconnected, Connecting, Connected, Failed }

public sealed partial class AiConnectionViewModel : ObservableObject, IDisposable
{
    private readonly AiSettingsStore settings;
    private readonly AiProviderFactory factory;
    private CancellationTokenSource? operation;
    private bool closed;

    [ObservableProperty] private AiProviderOption selectedProvider = AiProviderOption.All[0];
    [ObservableProperty] private string endpoint = "";
    [ObservableProperty] private string? model;
    [ObservableProperty] private IReadOnlyList<string> models = [];
    [ObservableProperty] private AiConnectionState state;
    [ObservableProperty] private bool isRefreshing;
    [ObservableProperty] private string notice = "";
    [ObservableProperty] private string keyNotice = "";
    [ObservableProperty] private AiConnectionReport report = new();

    public AiConnectionViewModel(AiSettingsStore settings, AiProviderFactory factory)
    {
        this.settings = settings;
        this.factory = factory;
        try
        {
            selectedProvider = Providers.FirstOrDefault(option => option.Kind == settings.ReadProvider()) ?? Providers[0];
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            Notice = "Saved AI settings could not be read.";
        }
        LoadProfile();
    }

    public IReadOnlyList<AiProviderOption> Providers => AiProviderOption.All;
    public AiSession? ActiveSession { get; private set; }
    public bool CanEdit => !closed && !IsRefreshing && State is AiConnectionState.Disconnected or AiConnectionState.Failed;

    public bool IsConnected => State == AiConnectionState.Connected;
    public bool CanCancel => State == AiConnectionState.Connecting || (IsRefreshing && operation is not null);
    public bool IsOllama => SelectedProvider.Kind == AiProviderKind.Ollama;
    public bool IsCloudOrCustom => !IsOllama;
    public bool HasKeyField => SelectedProvider.UsesKey;
    public bool EndpointEditable => SelectedProvider.EditableEndpoint;
    public string ModelLabel => IsOllama ? "Installed model" : "Model ID";
    public string ConnectionStatus => State switch
    {
        AiConnectionState.Connecting => "Connecting…",
        AiConnectionState.Connected => "Connected",
        AiConnectionState.Failed => "Connection failed",
        _ => "Not connected"
    };
    public string HomeAction => IsConnected ? "AI Settings" : "Connect AI";
    public string ConnectedDetails => ActiveSession is { } session ? $"{session.Provider.Name} · {session.Model}" : "";

    partial void OnSelectedProviderChanged(AiProviderOption value)
    {
        Model = null;
        Models = [];
        LoadProfile();
        OnPropertyChanged(nameof(IsOllama));
        OnPropertyChanged(nameof(IsCloudOrCustom));
        OnPropertyChanged(nameof(HasKeyField));
        OnPropertyChanged(nameof(EndpointEditable));
        OnPropertyChanged(nameof(ModelLabel));
    }

    partial void OnEndpointChanged(string value)
    {
        Model = null;
        Models = [];
        Report = new();
        ShowKeyStatus();
    }

    partial void OnStateChanged(AiConnectionState value)
    {
        OnPropertyChanged(nameof(IsConnected));
        OnPropertyChanged(nameof(ConnectionStatus));
        OnPropertyChanged(nameof(HomeAction));
        OnPropertyChanged(nameof(ConnectedDetails));
        UpdateActions();
    }

    partial void OnIsRefreshingChanged(bool value) => UpdateActions();

    private void UpdateActions()
    {
        OnPropertyChanged(nameof(CanEdit));
        OnPropertyChanged(nameof(CanCancel));
    }

    public async Task RefreshAsync(string enteredKey)
    {
        if (!CanEdit)
            return;
        using var current = operation = new CancellationTokenSource();
        IsRefreshing = true;
        Notice = "Refreshing models…";
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(current.Token);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            var (provider, _, _) = await PrepareAsync(enteredKey, deadline.Token);
            var available = await provider.ListModelsAsync(deadline.Token);
            deadline.Token.ThrowIfCancellationRequested();
            var selected = Model;
            Models = available ?? [];
            Model = available is not null && selected is not null && available.Contains(selected, StringComparer.Ordinal)
                ? selected : IsOllama ? null : selected;
            Notice = available switch
            {
                null => "This endpoint does not list models. Enter the model ID provided by its operator.",
                { Count: 0 } => IsOllama ? "No installed local models were found." : "The provider returned no compatible models.",
                _ => $"{available.Count} model(s) available. Choose the model you want to use."
            };
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            Notice = SafeMessage(ex, current.IsCancellationRequested);
        }
        finally
        {
            operation = null;
            IsRefreshing = false;
        }
    }

    public async Task ConnectAsync(string enteredKey)
    {
        if (!CanEdit)
            return;
        var modelId = Model?.Trim();
        Report = new();
        if (string.IsNullOrEmpty(modelId) || modelId.Length > 200 || modelId.Any(char.IsControl) ||
            (IsOllama && !Models.Contains(modelId, StringComparer.Ordinal)))
        {
            State = AiConnectionState.Failed;
            Notice = IsOllama ? "Refresh Models and select an installed local model."
                : "Select a discovered model or enter the provider's model ID.";
            return;
        }
        if (SelectedProvider.Kind == AiProviderKind.Gemini && modelId.StartsWith("models/", StringComparison.Ordinal))
            modelId = modelId["models/".Length..];

        State = AiConnectionState.Connecting;
        Notice = "Validating the selected model with a short streaming request…";
        using var current = operation = new CancellationTokenSource();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(current.Token);
        deadline.CancelAfter(TimeSpan.FromSeconds(60));
        try
        {
            var option = SelectedProvider;
            var (provider, baseUrl, key) = await PrepareAsync(enteredKey, deadline.Token);
            var validation = await AiConnectionValidator.ValidateAsync(provider, modelId, key is not null, deadline.Token);
            Report = validation.Report;
            deadline.Token.ThrowIfCancellationRequested();
            if (validation.Error is not null)
            {
                State = AiConnectionState.Failed;
                Notice = validation.Error;
                return;
            }

            await Task.Run(() => settings.SaveValidated(option.Kind, baseUrl, modelId, key), current.Token);
            current.Token.ThrowIfCancellationRequested();
            ActiveSession = new AiSession(provider, option, modelId, baseUrl);
            State = AiConnectionState.Connected;
            Notice = "Connection validated.";
            ShowKeyStatus();
        }
        catch (Exception ex) when (IsExpected(ex))
        {
            State = current.IsCancellationRequested ? AiConnectionState.Disconnected : AiConnectionState.Failed;
            Notice = SafeMessage(ex, current.IsCancellationRequested);
        }
        finally
        {
            operation = null;
        }
    }

    [RelayCommand]
    private void Disconnect()
    {
        if (!IsConnected)
            return;
        var session = ActiveSession;
        ActiveSession = null;
        State = AiConnectionState.Disconnected;
        Notice = "Disconnected. Connection settings were kept.";
        session?.Dispose();
    }

    [RelayCommand]
    private void Cancel() => operation?.Cancel();

    public async Task ResetKeyAsync()
    {
        if (!CanEdit || !HasKeyField)
            return;
        IsRefreshing = true;
        var kind = SelectedProvider.Kind;
        try
        {
            await Task.Run(() => settings.ResetKey(kind));
            ShowKeyStatus();
            Notice = "Saved API key cleared.";
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            Notice = "The saved API key could not be cleared.";
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task<(IAiProvider Provider, Uri Endpoint, string? Key)> PrepareAsync(
        string enteredKey, CancellationToken cancellationToken)
    {
        var option = SelectedProvider;
        var baseUrl = AiProviderFactory.NormalizeEndpoint(option, Endpoint);
        var key = option.UsesKey
            ? !string.IsNullOrWhiteSpace(enteredKey) ? enteredKey.Trim()
                : await Task.Run(() => settings.ReadKey(option.Kind, baseUrl), cancellationToken)
            : null;
        cancellationToken.ThrowIfCancellationRequested();
        return (factory.Create(option, baseUrl, key), baseUrl, key);
    }

    private void LoadProfile()
    {
        Notice = "";
        Report = new();
        try
        {
            var profile = settings.ReadProfile(SelectedProvider.Kind);
            Endpoint = profile?.Endpoint ?? SelectedProvider.DefaultEndpoint;
            if (!IsOllama && profile is { Model.Length: > 0 } previous)
                Models = [previous.Model];
        }
        catch (Exception ex) when (IsStorageError(ex))
        {
            Endpoint = SelectedProvider.DefaultEndpoint;
            Notice = "Saved AI settings could not be read.";
        }
        ShowKeyStatus();
    }

    private void ShowKeyStatus()
    {
        KeyNotice = "API keys are stored using Windows protection after a successful connection.";
        if (!HasKeyField)
            return;
        try
        {
            if (settings.HasKey(SelectedProvider.Kind, AiProviderFactory.NormalizeEndpoint(SelectedProvider, Endpoint)))
                KeyNotice = "A protected key is saved for this endpoint. Leave the field blank to reuse it.";
        }
        catch (AiProviderException) { }
        catch (Exception ex) when (IsStorageError(ex))
        {
            KeyNotice = "The saved credentials could not be read.";
        }
    }

    private static bool IsStorageError(Exception error) => error is IOException or InvalidDataException
        or UnauthorizedAccessException or JsonException or CryptographicException or FormatException;

    private static bool IsExpected(Exception error) => IsStorageError(error)
        || error is AiProviderException or HttpRequestException or OperationCanceledException;

    private static string SafeMessage(Exception error, bool cancelled) => error switch
    {
        OperationCanceledException => cancelled ? "Request cancelled." : "The provider did not respond in time. Check the service or retry.",
        AiProviderException known => known.Message,
        HttpRequestException => "Could not reach the provider. Check the API base URL, network, and local service.",
        _ => "The request or local AI settings could not be completed. Check access and retry."
    };

    public void Dispose()
    {
        closed = true;
        operation?.Cancel();
        ActiveSession?.Dispose();
        ActiveSession = null;
    }
}
