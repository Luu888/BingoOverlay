namespace BingoOverlay.Services;

public enum LotteryCommandKind
{
    None,
    Start,
    Close,
    Draw
}

public record LotteryCommand(LotteryCommandKind Kind, string? Name);

public static class LotteryCommandParser
{
    private static readonly LotteryCommand None = new(LotteryCommandKind.None, null);

    public static LotteryCommand Parse(string? message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return None;

        var tokens = message.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens.Length < 2 || !tokens[0].Equals("!loteria", StringComparison.OrdinalIgnoreCase))
            return None;

        if (tokens[1].Equals("start", StringComparison.OrdinalIgnoreCase))
        {
            var name = tokens.Length > 2 ? string.Join(' ', tokens[2..]) : null;

            return new LotteryCommand(LotteryCommandKind.Start, name);
        }

        if (tokens[1].Equals("zamknij", StringComparison.OrdinalIgnoreCase) && tokens.Length == 2)
            return new LotteryCommand(LotteryCommandKind.Close, null);

        if (tokens[1].Equals("losuj", StringComparison.OrdinalIgnoreCase) && tokens.Length == 2)
            return new LotteryCommand(LotteryCommandKind.Draw, null);

        return None;
    }
}
