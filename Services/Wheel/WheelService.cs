using BingoOverlay.Data;
using BingoOverlay.Models;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public class WheelService
{
    public const int MaxItems = 500;
    public const int MaxItemLength = 60;
    private const int MaxNameLength = 50;
    private const int HistoryLimit = 100;

    private readonly BingoDbContext _db;
    private readonly WheelRuntime _runtime;
    private readonly IWheelBroadcaster _broadcaster;
    private readonly IChatSender _chat;
    private readonly TimeProvider _time;

    public WheelService(
        BingoDbContext db,
        WheelRuntime runtime,
        IWheelBroadcaster broadcaster,
        IChatSender chat,
        TimeProvider time)
    {
        _db = db;
        _runtime = runtime;
        _broadcaster = broadcaster;
        _chat = chat;
        _time = time;
    }

    private DateTime Now => _time.GetUtcNow().UtcDateTime;

    public async Task EnsureDefaultAsync()
    {
        if (await _db.Wheels.AnyAsync())
            return;

        var wheel = new Wheel { Name = "Koło fortuny" };

        _db.Wheels.Add(wheel);
        await _db.SaveChangesAsync();

        (await GetSettingsAsync()).ActiveWheelId = wheel.Id;
        await _db.SaveChangesAsync();
    }

    public async Task<WheelState> GetStateAsync()
    {
        var settings = await GetSettingsAsync();

        var wheels = await _db.Wheels
            .OrderBy(x => x.Id)
            .Select(x => new WheelSummary(x.Id, x.Name, x.Items.Count))
            .ToListAsync();

        var active = wheels.FirstOrDefault(x => x.Id == settings.ActiveWheelId) ?? wheels.FirstOrDefault();

        var items = active == null
            ? []
            : await _db.WheelItems
                .Where(x => x.WheelId == active.Id)
                .OrderBy(x => x.Id)
                .Select(x => new WheelItemView(x.Id, x.Text))
                .ToListAsync();

        return new WheelState(wheels, active?.Id, active?.Name ?? string.Empty, items, settings.IsVisible, _runtime.Current(Now));
    }

    public async Task<string?> CreateWheelAsync(string? name)
    {
        name = name?.Trim() ?? string.Empty;

        var error = await ValidateNameAsync(name, 0);

        if (error != null)
            return error;

        var wheel = new Wheel { Name = name };

        _db.Wheels.Add(wheel);
        await _db.SaveChangesAsync();
        await SelectWheelAsync(wheel.Id);

        return null;
    }

    /// <summary>Tworzy od razu wypełnione koło; przy błędzie nie zostaje puste.</summary>
    public async Task<string?> CreateWheelFromListAsync(string? name, string? text)
    {
        name = name?.Trim() ?? string.Empty;

        var lines = SplitLines(text);
        var error = await ValidateNameAsync(name, 0) ?? ValidateLines(lines, existing: 0);

        if (error != null)
            return error;

        var wheel = new Wheel { Name = name, Items = lines.Select(x => new WheelItem { Text = x }).ToList() };

        _db.Wheels.Add(wheel);
        await _db.SaveChangesAsync();
        await SelectWheelAsync(wheel.Id);

        return null;
    }

    public async Task<string?> RenameWheelAsync(int id, string? name)
    {
        name = name?.Trim() ?? string.Empty;

        var wheel = await _db.Wheels.FindAsync(id);

        if (wheel == null)
            return "Nie znaleziono koła.";

        var error = await ValidateNameAsync(name, id);

        if (error != null)
            return error;

        wheel.Name = name;
        await _db.SaveChangesAsync();
        await PublishAsync();

        return null;
    }

    public async Task<string?> DeleteWheelAsync(int id)
    {
        var wheel = await _db.Wheels.FindAsync(id);

        if (wheel == null)
            return "Nie znaleziono koła.";

        if (await _db.Wheels.CountAsync() == 1)
            return "To jedyne koło. Dodaj inne, zanim je usuniesz.";

        var settings = await GetSettingsAsync();

        _db.Wheels.Remove(wheel);
        await _db.SaveChangesAsync();

        if (settings.ActiveWheelId == id)
        {
            settings.ActiveWheelId = await _db.Wheels.OrderBy(x => x.Id).Select(x => x.Id).FirstAsync();
            await _db.SaveChangesAsync();
        }

        await PublishAsync();

        return null;
    }

    public async Task<string?> SelectWheelAsync(int id)
    {
        if (!await _db.Wheels.AnyAsync(x => x.Id == id))
            return "Nie znaleziono koła.";

        (await GetSettingsAsync()).ActiveWheelId = id;
        await _db.SaveChangesAsync();
        await PublishAsync();

        return null;
    }

    /// <summary>Każda niepusta linia to osobne pole koła.</summary>
    public async Task<string?> AddItemsAsync(int wheelId, string? text)
    {
        var lines = SplitLines(text);

        if (!await _db.Wheels.AnyAsync(x => x.Id == wheelId))
            return "Nie znaleziono koła.";

        var error = ValidateLines(lines, await _db.WheelItems.CountAsync(x => x.WheelId == wheelId));

        if (error != null)
            return error;

        _db.WheelItems.AddRange(lines.Select(x => new WheelItem { WheelId = wheelId, Text = x }));
        await _db.SaveChangesAsync();
        await PublishAsync();

        return null;
    }

    public async Task RemoveItemAsync(int itemId)
    {
        var item = await _db.WheelItems.FindAsync(itemId);

        if (item == null)
            return;

        _db.WheelItems.Remove(item);
        await _db.SaveChangesAsync();
        await PublishAsync();
    }

    /// <summary>Usuwa z koła wszystkie pola o tej treści.</summary>
    public async Task RemoveValueAsync(int wheelId, string? text)
    {
        var matching = await _db.WheelItems
            .Where(x => x.WheelId == wheelId && x.Text == text)
            .ToListAsync();

        if (matching.Count == 0)
            return;

        _db.WheelItems.RemoveRange(matching);
        await _db.SaveChangesAsync();
        await PublishAsync();
    }

    public async Task SetVisibleAsync(bool visible)
    {
        (await GetSettingsAsync()).IsVisible = visible;
        await _db.SaveChangesAsync();
        await PublishAsync();
    }

    public async Task SetAnnounceInChatAsync(bool announce)
    {
        (await GetSettingsAsync()).AnnounceInChat = announce;
        await _db.SaveChangesAsync();
    }

    public async Task<string?> SpinAsync(string? wheelName = null)
    {
        if (_runtime.IsSpinning(Now))
            return "Koło już się kręci.";

        var settings = await GetSettingsAsync();
        var wheels = await _db.Wheels.OrderBy(x => x.Id).ToListAsync();

        // Porównanie w pamięci, bo SQLite nie zmienia wielkości polskich liter.
        var wheel = string.IsNullOrWhiteSpace(wheelName)
            ? wheels.FirstOrDefault(x => x.Id == settings.ActiveWheelId) ?? wheels.FirstOrDefault()
            : wheels.FirstOrDefault(x => x.Name.Equals(wheelName.Trim(), StringComparison.OrdinalIgnoreCase));

        if (wheel == null)
            return "Nie znaleziono koła o takiej nazwie.";

        var entries = await _db.WheelItems
            .Where(x => x.WheelId == wheel.Id)
            .OrderBy(x => x.Id)
            .Select(x => new { x.Id, x.Text })
            .ToListAsync();

        var items = entries.Select(x => x.Text).ToList();

        if (items.Count < 2)
            return $"Koło „{wheel.Name}” potrzebuje co najmniej 2 pól.";

        var seconds = await _db.WheelAppearance.Select(x => (int?)x.SpinSeconds).FirstOrDefaultAsync()
                      ?? new WheelAppearance().SpinSeconds;

        var record = new WheelSpin
        {
            WheelName = wheel.Name,
            SpunAt = Now,
            DurationMs = seconds * 1000
        };

        var winner = Random.Shared.Next(items.Count);
        record.Result = items[winner];

        // Gdzie w obrębie zwycięskiego wycinka zatrzyma się wskaźnik (-0.4..0.4 jego szerokości).
        var offset = Random.Shared.NextDouble() * 0.8 - 0.4;
        var view = new WheelSpinView(
            0, wheel.Id, wheel.Name, entries[winner].Id, items, winner, offset, record.DurationMs, 0);

        _db.WheelSpins.Add(record);
        await _db.SaveChangesAsync();

        if (!_runtime.TryBegin(new RunningSpin(view with { Id = record.Id }, record.SpunAt)))
        {
            _db.WheelSpins.Remove(record);
            await _db.SaveChangesAsync();

            return "Koło już się kręci.";
        }

        settings.ActiveWheelId = wheel.Id;
        await _db.SaveChangesAsync();
        await PublishAsync();

        if (settings.AnnounceInChat)
            _ = AnnounceAsync(_chat, _time, record);

        return null;
    }

    /// <summary>Zakończone zakręcenia, od najnowszego. Trwające jest ukryte, żeby nie zdradzić wyniku.</summary>
    public async Task<List<WheelSpin>> GetHistoryAsync()
    {
        var now = Now;

        var spins = await _db.WheelSpins
            .OrderByDescending(x => x.Id)
            .Take(HistoryLimit)
            .ToListAsync();

        return spins.Where(x => x.SpunAt.AddMilliseconds(x.DurationMs) <= now).ToList();
    }

    // Statyczna: działa po zamknięciu zakresu DI, więc nie może dotykać DbContext.
    private static async Task AnnounceAsync(IChatSender chat, TimeProvider time, WheelSpin spin)
    {
        try
        {
            await Task.Delay(TimeSpan.FromMilliseconds(spin.DurationMs), time);
            await chat.SendAsync($"🎡 {spin.WheelName}: wypada „{spin.Result}”!");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Wheel announce error: {ex.Message}");
        }
    }

    private static string[] SplitLines(string? text) =>
        (text ?? string.Empty).Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static string? ValidateLines(string[] lines, int existing)
    {
        if (lines.Length == 0)
            return "Wpisz treść pola.";

        if (lines.Any(x => x.Length > MaxItemLength))
            return $"Pole może mieć najwyżej {MaxItemLength} znaków.";

        return existing + lines.Length > MaxItems ? $"Koło może mieć najwyżej {MaxItems} pól." : null;
    }

    private async Task<string?> ValidateNameAsync(string name, int id)
    {
        if (name.Length is < 1 or > MaxNameLength)
            return $"Nazwa koła musi mieć od 1 do {MaxNameLength} znaków.";

        var others = await _db.Wheels.Where(x => x.Id != id).Select(x => x.Name).ToListAsync();

        return others.Any(x => x.Equals(name, StringComparison.OrdinalIgnoreCase))
            ? "Koło o takiej nazwie już istnieje."
            : null;
    }

    public async Task<WheelSettings> GetSettingsAsync()
    {
        var settings = await _db.WheelSettings.FirstOrDefaultAsync();

        if (settings != null)
            return settings;

        settings = new WheelSettings();

        _db.WheelSettings.Add(settings);
        await _db.SaveChangesAsync();

        return settings;
    }

    private async Task PublishAsync() =>
        await _broadcaster.PublishAsync(await GetStateAsync());
}
