namespace BingoOverlay.Models;

public class Lottery
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Command { get; set; } = "!ticket";

    public int SubscriberMultiplier { get; set; } = 5;

    public int WinnerCount { get; set; } = 1;

    public int TimerSeconds { get; set; }

    public bool IsDefault { get; set; }
}
