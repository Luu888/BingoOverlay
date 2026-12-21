namespace BingoOverlay.Services;

public record LotteryWinnerView(string Name, double Chance);

public record LotteryState(
    string Status,
    string? Name,
    string? Command,
    DateTimeOffset? EndsAt,
    int Entries,
    IReadOnlyList<LotteryWinnerView> Winners,
    DateTimeOffset? FinishedAt)
{
    public static LotteryState Idle { get; } = new("idle", null, null, null, 0, [], null);
}
