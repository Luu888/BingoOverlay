using System.Text.RegularExpressions;
using BingoOverlay.Models;

namespace BingoOverlay.Services;

public static partial class LotteryValidator
{
    [GeneratedRegex(@"^![\p{L}\p{N}_]{1,30}$")]
    private static partial Regex CommandPattern();

    public static string? Validate(Lottery candidate, IEnumerable<Lottery> others)
    {
        var name = candidate.Name?.Trim() ?? string.Empty;
        var command = candidate.Command?.Trim() ?? string.Empty;

        if (name.Length is < 1 or > 50)
            return "Nazwa losowania musi mieć od 1 do 50 znaków.";

        if (!CommandPattern().IsMatch(command))
            return "Komenda musi zaczynać się od ! i składać się z liter, cyfr lub _ (bez spacji, do 30 znaków).";

        if (command.StartsWith("!bingo", StringComparison.OrdinalIgnoreCase)
            || command.Equals("!loteria", StringComparison.OrdinalIgnoreCase)
            || WheelCommandParser.TryParse(command, out _))
            return "Ta komenda jest zarezerwowana.";

        if (candidate.WinnerCount is < 1 or > 100)
            return "Liczba zwycięzców musi być w zakresie 1–100.";

        if (candidate.SubscriberMultiplier is < 1 or > 100)
            return "Mnożnik suba musi być w zakresie 1–100.";

        if (candidate.TimerSeconds is < 0 or > 86400)
            return "Timer musi być w zakresie 0–86400 sekund.";

        var rest = others.Where(x => x.Id != candidate.Id).ToList();

        if (rest.Any(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            return "Losowanie o takiej nazwie już istnieje.";

        if (rest.Any(x => x.Command.Equals(command, StringComparison.OrdinalIgnoreCase)))
            return "Ta komenda jest już używana przez inne losowanie.";

        return null;
    }
}
