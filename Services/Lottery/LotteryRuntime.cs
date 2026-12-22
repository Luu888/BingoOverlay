namespace BingoOverlay.Services;

public record ActiveLottery(int RunId, string Name, string Command, DateTimeOffset? EndsAt, bool EntriesClosed = false);

public class LotteryRuntime
{
    private const long PublishIntervalMs = 500;

    private ActiveLottery? _active;
    private int _entryCount;
    private long _lastPublishTick;
    private int _publishPending;
    private int _lastResultRunId;

    public SemaphoreSlim DrawGate { get; } = new(1, 1);

    public ActiveLottery? Active => Volatile.Read(ref _active);

    public int EntryCount => Volatile.Read(ref _entryCount);

    public int? LastResultRunId => Volatile.Read(ref _lastResultRunId) is var id and > 0 ? id : null;

    public void SetLastResultRunId(int runId) => Volatile.Write(ref _lastResultRunId, runId);

    public event Action? Changed;

    public void SetActive(ActiveLottery? active, int entries = 0)
    {
        Volatile.Write(ref _entryCount, entries);
        Volatile.Write(ref _active, active);
        Changed?.Invoke();
    }

    public int IncrementEntries() => Interlocked.Increment(ref _entryCount);

    public bool TryClaimImmediatePublish()
    {
        var now = Environment.TickCount64;
        var last = Interlocked.Read(ref _lastPublishTick);

        if (now - last < PublishIntervalMs)
            return false;

        Interlocked.Exchange(ref _lastPublishTick, now);

        return true;
    }

    public bool TryMarkPending() => Interlocked.CompareExchange(ref _publishPending, 1, 0) == 0;

    public void ClearPending()
    {
        Interlocked.Exchange(ref _lastPublishTick, Environment.TickCount64);
        Interlocked.Exchange(ref _publishPending, 0);
    }

    public LotteryState? OpenState()
    {
        var active = Active;

        if (active == null)
            return null;

        return new LotteryState("open", active.Name, active.Command, active.EndsAt, EntryCount, [], null, active.EntriesClosed);
    }
}
