namespace BingoOverlay.Services;

/// <summary>Komenda czatu !sounds: lista fraz, które odtwarzają dźwięk.</summary>
public static class SoundsCommand
{
    public const string Name = "!sounds";

    // Limit długości wiadomości na czacie Twitcha.
    private const int MaxMessageLength = 500;
    private const string Prefix = "Dostępne dźwięki: ";

    public static IReadOnlyList<string> BuildMessages(IEnumerable<string> names)
    {
        var messages = new List<string>();
        var current = string.Empty;

        foreach (var name in names)
        {
            if (current.Length == 0)
            {
                current = Prefix + name;
            }
            else if (current.Length + 2 + name.Length <= MaxMessageLength)
            {
                current += ", " + name;
            }
            else
            {
                messages.Add(current);
                current = Prefix + name;
            }
        }

        if (current.Length > 0)
            messages.Add(current);

        return messages;
    }
}
