using System.Globalization;
using System.Text.RegularExpressions;
using BingoOverlay.Data;
using BingoOverlay.Hubs;
using BingoOverlay.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public partial class LotteryAppearanceService
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    private readonly BingoDbContext _db;
    private readonly IHubContext<BingoHub> _hub;

    public LotteryAppearanceService(BingoDbContext db, IHubContext<BingoHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task<LotteryAppearance> GetAsync()
    {
        var appearance = await _db.LotteryAppearance.FirstOrDefaultAsync();

        if (appearance != null)
            return appearance;

        appearance = new LotteryAppearance();

        _db.LotteryAppearance.Add(appearance);
        await _db.SaveChangesAsync();

        return appearance;
    }

    public async Task<string?> SaveAsync(LotteryAppearance input)
    {
        var colors = new[]
        {
            input.TicketColor, input.TicketColorEnd, input.WinnerColor,
            input.WinnerColorEnd, input.TextColor, input.StubColor
        };

        if (colors.Any(x => x == null || !HexColor().IsMatch(x)))
            return "Kolory muszą mieć format #rrggbb.";

        if (input.StubOpacity is < 0 or > 100)
            return "Krycie odcinka musi być w zakresie 0–100.";

        var appearance = await GetAsync();

        appearance.TicketColor = input.TicketColor.ToLowerInvariant();
        appearance.TicketColorEnd = input.TicketColorEnd.ToLowerInvariant();
        appearance.WinnerColor = input.WinnerColor.ToLowerInvariant();
        appearance.WinnerColorEnd = input.WinnerColorEnd.ToLowerInvariant();
        appearance.TextColor = input.TextColor.ToLowerInvariant();
        appearance.StubColor = input.StubColor.ToLowerInvariant();
        appearance.StubOpacity = input.StubOpacity;

        await _db.SaveChangesAsync();
        await PublishAsync(appearance);

        return null;
    }

    public async Task ResetAsync()
    {
        var defaults = new LotteryAppearance();
        var appearance = await GetAsync();

        appearance.TicketColor = defaults.TicketColor;
        appearance.TicketColorEnd = defaults.TicketColorEnd;
        appearance.WinnerColor = defaults.WinnerColor;
        appearance.WinnerColorEnd = defaults.WinnerColorEnd;
        appearance.TextColor = defaults.TextColor;
        appearance.StubColor = defaults.StubColor;
        appearance.StubOpacity = defaults.StubOpacity;

        await _db.SaveChangesAsync();
        await PublishAsync(appearance);
    }

    public static IReadOnlyDictionary<string, string> ToCssVariables(LotteryAppearance appearance) =>
        new Dictionary<string, string>
        {
            ["--ticket-start"] = appearance.TicketColor,
            ["--ticket-end"] = appearance.TicketColorEnd,
            ["--winner-start"] = appearance.WinnerColor,
            ["--winner-end"] = appearance.WinnerColorEnd,
            ["--lottery-text"] = appearance.TextColor,
            ["--stub-bg"] = ToRgba(appearance.StubColor, appearance.StubOpacity / 100.0),
            ["--stub-border"] = ToRgba(appearance.TextColor, 0.38),
            ["--ticket-glow"] = ToRgba(appearance.TicketColor, 0.65),
            ["--winner-glow"] = ToRgba(appearance.WinnerColor, 0.6)
        };

    public static string ToCss(LotteryAppearance appearance) =>
        ":root{" + string.Join(";", ToCssVariables(appearance).Select(x => $"{x.Key}:{x.Value}")) + "}";

    private Task PublishAsync(LotteryAppearance appearance) =>
        _hub.Clients.All.SendAsync("LotteryAppearanceUpdated", ToCssVariables(appearance));

    private static string ToRgba(string hex, double alpha)
    {
        var r = int.Parse(hex.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var g = int.Parse(hex.AsSpan(3, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var b = int.Parse(hex.AsSpan(5, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        return string.Create(CultureInfo.InvariantCulture, $"rgba({r},{g},{b},{alpha:0.##})");
    }
}
