namespace BingoOverlay.Services;

public static class WheelCommandParser
{
    /// <summary>Rozpoznaje <c>!kolo [nazwa]</c> (także <c>!koło</c>).</summary>
    public static bool TryParse(string? message, out string? wheelName)
    {
        wheelName = null;

        var tokens = message?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens is not { Length: > 0 })
            return false;

        if (!tokens[0].Equals("!kolo", StringComparison.OrdinalIgnoreCase)
            && !tokens[0].Equals("!koło", StringComparison.OrdinalIgnoreCase))
            return false;

        if (tokens.Length > 1)
            wheelName = string.Join(' ', tokens[1..]);

        return true;
    }
}
