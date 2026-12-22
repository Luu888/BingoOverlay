using System.Globalization;

namespace BingoOverlay.Services;

public static class LotteryMessages
{
    private const int MaxMessageLength = 450;
    private static readonly CultureInfo Polish = CultureInfo.GetCultureInfo("pl-PL");

    public static string Start(string name, string command, int multiplier, int timerSeconds)
    {
        var text = $"🎟️ Losowanie „{name}” wystartowało! Wpisz {command}, żeby wziąć udział (suby mają x{multiplier} szans).";

        return timerSeconds > 0 ? $"{text} Czas: {timerSeconds} s." : text;
    }

    public static string EntriesClosed(string name, int count) =>
        $"🔒 Zapisy do losowania „{name}” zostały zamknięte. Zapisanych: {count}.";

    public static string NoEntries() => "Nikt się nie zapisał do losowania.";

    public static IReadOnlyList<string> Winners(IReadOnlyList<(string Name, double Chance)> winners, bool redraw = false)
    {
        if (winners.Count == 0)
            return [NoEntries()];

        var lead = redraw ? "🔁 Ponowne losowanie! " : "🎉 ";

        if (winners.Count == 1)
            return [$"{lead}Wygrywa @{winners[0].Name}! Szansa na wygraną: {FormatChance(winners[0].Chance)}%."];

        var items = winners.Select(x => $"@{x.Name} ({FormatChance(x.Chance)}%)").ToList();
        var messages = new List<string>();
        var current = $"{lead}Wygrali: ";
        var hasItem = false;

        foreach (var item in items)
        {
            var addition = hasItem ? $", {item}" : item;

            if (hasItem && current.Length + addition.Length + 1 > MaxMessageLength)
            {
                messages.Add(current + ",");
                current = string.Empty;
                addition = item;
            }

            current += addition;
            hasItem = true;
        }

        messages.Add(current + ".");

        return messages;
    }

    private static string FormatChance(double chance) => chance.ToString("0.0", Polish);
}
