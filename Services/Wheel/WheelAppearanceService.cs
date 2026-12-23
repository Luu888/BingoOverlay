using System.Text.RegularExpressions;
using BingoOverlay.Data;
using BingoOverlay.Hubs;
using BingoOverlay.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public partial class WheelAppearanceService
{
    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    private readonly BingoDbContext _db;
    private readonly IHubContext<BingoHub> _hub;

    public WheelAppearanceService(BingoDbContext db, IHubContext<BingoHub> hub)
    {
        _db = db;
        _hub = hub;
    }

    public async Task<WheelAppearance> GetAsync()
    {
        var appearance = await _db.WheelAppearance.FirstOrDefaultAsync();

        if (appearance != null)
            return appearance;

        appearance = new WheelAppearance();

        _db.WheelAppearance.Add(appearance);
        await _db.SaveChangesAsync();

        return appearance;
    }

    public async Task<string?> SaveAsync(WheelAppearance input)
    {
        var colors = new[]
        {
            input.Color1, input.Color2, input.Color3, input.Color4,
            input.TextColor, input.RimColor, input.PointerColor
        };

        if (colors.Any(x => x == null || !HexColor().IsMatch(x)))
            return "Kolory muszą mieć format #rrggbb.";

        if (input.Size is < 200 or > 1000)
            return "Rozmiar koła musi być w zakresie 200–1000 px.";

        if (input.SpinSeconds is < 3 or > 20)
            return "Czas kręcenia musi być w zakresie 3–20 sekund.";

        var appearance = await GetAsync();

        input.Id = appearance.Id;
        _db.Entry(appearance).CurrentValues.SetValues(input);

        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("WheelAppearanceUpdated", appearance);

        return null;
    }

    public Task<string?> ResetAsync() => SaveAsync(new WheelAppearance());
}
