using BingoOverlay.Models.Enums;

namespace BingoOverlay.Models;

public class LotteryRun
{
    public int Id { get; set; }

    public int? LotteryId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Command { get; set; } = string.Empty;

    public int SubscriberMultiplier { get; set; }

    public int WinnerCount { get; set; }

    public int TimerSeconds { get; set; }

    public DateTimeOffset StartedAt { get; set; }

    public DateTimeOffset? EndsAt { get; set; }

    public LotteryStatus Status { get; set; }

    public DateTimeOffset? FinishedAt { get; set; }

    public int TotalEntries { get; set; }

    public double TotalWeight { get; set; }

    public int DrawCount { get; set; } = 1;

    public bool EntriesClosed { get; set; }

    public List<LotteryWinner> Winners { get; set; } = [];
}
