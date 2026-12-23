namespace BingoOverlay.Services;

public record WheelSummary(int Id, string Name, int ItemCount);

public record WheelItemView(int Id, string Text);

/// <summary>Migawka jednego zakręcenia: nakładka i panel liczą z niej ten sam obrót.</summary>
public record WheelSpinView(
    int Id,
    int WheelId,
    string WheelName,
    int WinnerItemId,
    IReadOnlyList<string> Items,
    int WinnerIndex,
    double Offset,
    int DurationMs,
    int ElapsedMs);

public record WheelState(
    IReadOnlyList<WheelSummary> Wheels,
    int? ActiveId,
    string Name,
    IReadOnlyList<WheelItemView> Items,
    bool Visible,
    WheelSpinView? Spin);
