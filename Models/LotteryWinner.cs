namespace BingoOverlay.Models;

public class LotteryWinner
{
    public int Id { get; set; }

    public int RunId { get; set; }

    public LotteryRun? Run { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string UserName { get; set; } = string.Empty;

    public int Weight { get; set; }

    public double ChancePercent { get; set; }

    public int Position { get; set; }

    public int Round { get; set; } = 1;
}
