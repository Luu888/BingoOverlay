using System.Text.RegularExpressions;
using BingoOverlay.Data;
using BingoOverlay.Hubs;
using BingoOverlay.Models;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public record RankingRow(string Name, int Wins, int Podiums, int Starts);

public record RaceSummary(DateTime FinishedAt, int Racers, IReadOnlyList<string> Podium);

public partial class RaceService
{
    public const string StartCommand = "!wyscig";
    private const int HistoryLimit = 20;

    [GeneratedRegex("^#[0-9a-fA-F]{6}$")]
    private static partial Regex HexColor();

    private readonly BingoDbContext _db;
    private readonly RaceRuntime _runtime;
    private readonly IHubContext<BingoHub> _hub;
    private readonly IChatSender _chat;
    private readonly TimeProvider _time;

    public RaceService(
        BingoDbContext db,
        RaceRuntime runtime,
        IHubContext<BingoHub> hub,
        IChatSender chat,
        TimeProvider time)
    {
        _db = db;
        _runtime = runtime;
        _hub = hub;
        _chat = chat;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public RaceState GetState() => _runtime.Snapshot(Now);

    public async Task<RaceSettings> GetSettingsAsync()
    {
        var settings = await _db.RaceSettings.FirstOrDefaultAsync();

        if (settings != null)
            return settings;

        settings = new RaceSettings();

        _db.RaceSettings.Add(settings);
        await _db.SaveChangesAsync();

        return settings;
    }

    public async Task<string?> StartAsync(bool demo = false, bool enforceCooldown = false)
    {
        var settings = await GetSettingsAsync();

        var rules = new RaceRules(
            settings.JoinCommand,
            settings.BoostCommand,
            settings.BoostEnabled,
            settings.BoostCooldownSeconds,
            settings.JoinSeconds,
            settings.RaceSeconds,
            settings.MaxRacers,
            settings.AnnounceInChat);

        var cooldown = enforceCooldown ? TimeSpan.FromMinutes(settings.CooldownMinutes) : TimeSpan.Zero;
        var opened = _runtime.TryOpen(rules, demo, Now, cooldown);

        if (opened == RaceOpenResult.Busy)
            return "Wyścig już trwa.";

        if (opened == RaceOpenResult.Cooldown)
        {
            var left = _runtime.CooldownLeft(cooldown, Now);

            return $"Następny wyścig można włączyć za {(int)left.TotalMinutes} min {left.Seconds} s.";
        }

        await PublishAsync();

        if (!demo && settings.AnnounceInChat)
            await _chat.SendAsync(
                $"🍬 {settings.Title}! Wpisz {settings.JoinCommand}, żeby dołączyć ({settings.JoinSeconds} s)."
                + (settings.BoostEnabled ? $" W trakcie biegu dopinguj przez {settings.BoostCommand}." : ""));

        return null;
    }

    public async Task<string?> CancelAsync()
    {
        if (!_runtime.Cancel())
            return "Żaden wyścig nie trwa.";

        await PublishAsync();

        return null;
    }

    public async Task<string?> SaveRulesAsync(RaceSettings input)
    {
        var join = input.JoinCommand?.Trim().ToLowerInvariant() ?? string.Empty;
        var boost = input.BoostCommand?.Trim().ToLowerInvariant() ?? string.Empty;

        if (!IsCommand(join) || !IsCommand(boost))
            return "Komenda musi zaczynać się od „!”, nie mieć spacji i mieć od 2 do 25 znaków.";

        if (join == boost)
            return "Komenda zapisu i dopingu muszą się różnić.";

        if (new[] { join, boost }.Any(x => x is StartCommand or "!wyścig"))
            return "Komenda !wyscig służy do otwierania zapisów.";

        if (input.JoinSeconds is < 10 or > 180)
            return "Czas zapisów musi być w zakresie 10–180 sekund.";

        if (input.RaceSeconds is < 10 or > 60)
            return "Długość biegu musi być w zakresie 10–60 sekund.";

        if (input.MaxRacers is < 2 or > 12)
            return "Liczba torów musi być w zakresie 2–12.";

        if (input.BoostCooldownSeconds is < 1 or > 10)
            return "Przerwa między dopingiem musi być w zakresie 1–10 sekund.";

        if (input.CooldownMinutes is < 0 or > 120)
            return "Odstęp między wyścigami musi być w zakresie 0–120 minut.";

        var settings = await GetSettingsAsync();

        settings.CooldownMinutes = input.CooldownMinutes;
        settings.StartSubscribers = input.StartSubscribers;
        settings.StartVips = input.StartVips;
        settings.StartModerators = input.StartModerators;
        settings.JoinCommand = join;
        settings.BoostCommand = boost;
        settings.BoostEnabled = input.BoostEnabled;
        settings.BoostCooldownSeconds = input.BoostCooldownSeconds;
        settings.JoinSeconds = input.JoinSeconds;
        settings.RaceSeconds = input.RaceSeconds;
        settings.MaxRacers = input.MaxRacers;
        settings.AnnounceInChat = input.AnnounceInChat;

        await _db.SaveChangesAsync();

        return null;
    }

    public async Task<string?> SaveLookAsync(RaceSettings input)
    {
        var title = input.Title?.Trim() ?? string.Empty;

        if (title.Length is < 1 or > 40)
            return "Tytuł musi mieć od 1 do 40 znaków.";

        var colors = new[] { input.TrackColor, input.StripeColor, input.TextColor, input.AccentColor };

        if (colors.Any(x => x == null || !HexColor().IsMatch(x)))
            return "Kolory muszą mieć format #rrggbb.";

        if (input.Width is < 500 or > 1600)
            return "Szerokość musi być w zakresie 500–1600 px.";

        var settings = await GetSettingsAsync();

        settings.Title = title;
        settings.TrackColor = input.TrackColor;
        settings.StripeColor = input.StripeColor;
        settings.TextColor = input.TextColor;
        settings.AccentColor = input.AccentColor;
        settings.Width = input.Width;

        await _db.SaveChangesAsync();
        await _hub.Clients.All.SendAsync("RaceAppearanceUpdated", settings);

        return null;
    }

    public async Task SaveResultsAsync(IReadOnlyList<RaceStanding> results)
    {
        _db.Races.Add(new Race
        {
            FinishedAt = Now,
            Participants = results
                .Select(x => new RaceParticipant { UserId = x.UserId, Name = x.Name, Place = x.Place })
                .ToList()
        });

        await _db.SaveChangesAsync();
    }

    public async Task<List<RankingRow>> GetRankingAsync()
    {
        var entries = await _db.RaceParticipants.AsNoTracking().OrderBy(x => x.Id).ToListAsync();

        return entries
            .GroupBy(x => x.UserId)
            .Select(x => new RankingRow(
                x.Last().Name,
                x.Count(p => p.Place == 1),
                x.Count(p => p.Place <= 3),
                x.Count()))
            .OrderByDescending(x => x.Wins)
            .ThenByDescending(x => x.Podiums)
            .ThenBy(x => x.Starts)
            .ThenBy(x => x.Name)
            .ToList();
    }

    public async Task<List<RaceSummary>> GetHistoryAsync()
    {
        var races = await _db.Races
            .AsNoTracking()
            .Include(x => x.Participants)
            .OrderByDescending(x => x.Id)
            .Take(HistoryLimit)
            .ToListAsync();

        return races
            .Select(x => new RaceSummary(
                DateTime.SpecifyKind(x.FinishedAt, DateTimeKind.Utc).ToLocalTime(),
                x.Participants.Count,
                x.Participants.OrderBy(p => p.Place).Take(3).Select(p => p.Name).ToList()))
            .ToList();
    }

    public async Task ResetRankingAsync()
    {
        await _db.RaceParticipants.ExecuteDeleteAsync();
        await _db.Races.ExecuteDeleteAsync();
    }

    private static bool IsCommand(string value) =>
        value.Length is >= 2 and <= 25 && value.StartsWith('!') && !value.Any(char.IsWhiteSpace);

    private Task PublishAsync() => _hub.Clients.All.SendAsync("RaceUpdated", GetState());
}
