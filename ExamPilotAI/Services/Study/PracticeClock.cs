namespace ExamPilotAI.Services.Study;

internal sealed class PracticeClock(TimeProvider time)
{
    private long accumulated;
    private long? activeSince;

    public long ElapsedMilliseconds => accumulated + (activeSince is long start ? (long)time.GetElapsedTime(start).TotalMilliseconds : 0);

    public void Reset(long elapsed)
    {
        accumulated = elapsed;
        activeSince = null;
    }

    public void Resume() => activeSince ??= time.GetTimestamp();

    public void Pause()
    {
        accumulated = ElapsedMilliseconds;
        activeSince = null;
    }
}
