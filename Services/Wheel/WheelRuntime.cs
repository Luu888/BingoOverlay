namespace BingoOverlay.Services;

public record RunningSpin(WheelSpinView View, DateTime StartedAt);

public class WheelRuntime
{
    /// <summary>Jak długo po zatrzymaniu koła wynik zostaje na ekranie.</summary>
    public const int ResultVisibleMs = 8000;

    private readonly object _gate = new();
    private RunningSpin? _last;

    public bool IsSpinning(DateTime now)
    {
        lock (_gate)
            return _last != null && now < _last.StartedAt.AddMilliseconds(_last.View.DurationMs);
    }

    public bool TryBegin(RunningSpin spin)
    {
        lock (_gate)
        {
            if (_last != null && spin.StartedAt < _last.StartedAt.AddMilliseconds(_last.View.DurationMs))
                return false;

            _last = spin;

            return true;
        }
    }

    public WheelSpinView? Current(DateTime now)
    {
        lock (_gate)
        {
            if (_last == null)
                return null;

            var elapsed = (now - _last.StartedAt).TotalMilliseconds;

            return elapsed < _last.View.DurationMs + ResultVisibleMs
                ? _last.View with { ElapsedMs = (int)Math.Max(0, elapsed) }
                : null;
        }
    }
}
