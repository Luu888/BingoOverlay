namespace BingoOverlay.Models;

public class LotteryEntry
{
    public int Id { get; set; }

    public int RunId { get; set; }

    public LotteryRun? Run { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public bool IsSubscriber { get; set; }

    public int Weight { get; set; } = 1;
}
