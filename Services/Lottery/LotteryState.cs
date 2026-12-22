namespace BingoOverlay.Services;

public record LotteryWinnerView(string Name, double Chance);

public record LotteryEntryView(string Name, int Weight, bool IsSubscriber);

public record LotteryState(
    string Status,
    string? Name,
    string? Command,
    DateTimeOffset? EndsAt,
    int Entries,
    IReadOnlyList<LotteryWinnerView> Winners,
    DateTimeOffset? FinishedAt,
    bool EntriesClosed = false)
{
    public static LotteryState Idle { get; } = new("idle", null, null, null, 0, [], null);
}
