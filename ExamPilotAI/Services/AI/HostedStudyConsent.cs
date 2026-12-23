namespace ExamPilotAI.Services.AI;

internal sealed class HostedStudyConsent
{
    private (AiProviderKind Provider, Uri Endpoint)? accepted;

    public bool Allow(AiSession session, Func<AiSession, bool>? confirm)
    {
        if (session.Endpoint is not { } endpoint)
            return false;
        if (session.Provider.Kind == AiProviderKind.Ollama && endpoint.IsLoopback)
            return true;

        var destination = (session.Provider.Kind, endpoint);
        if (accepted == destination)
            return true;

        accepted = null;
        if (confirm?.Invoke(session) != true)
            return false;
        accepted = destination;
        return true;
    }

    public void Reset() => accepted = null;
}
