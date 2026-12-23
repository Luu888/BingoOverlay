using BingoOverlay.Data;
using BingoOverlay.Models;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public class MessageTriggerService
{
    public const long MaxFileSizeBytes = 10 * 1024 * 1024;
    public const string UrlPrefix = "/audio/triggers/";

    private static readonly string[] AllowedExtensions = [".mp3", ".wav", ".ogg", ".m4a", ".aac", ".flac", ".webm"];

    private readonly BingoDbContext _db;
    private readonly IWebHostEnvironment _env;

    public MessageTriggerService(BingoDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    private string StoragePath => Path.Combine(_env.WebRootPath, "audio", "triggers");

    public Task<List<MessageTrigger>> GetAllAsync() =>
        _db.MessageTriggers.OrderBy(x => x.Id).ToListAsync();

    public async Task<MessageTriggerSettings> GetSettingsAsync()
    {
        var settings = await _db.MessageTriggerSettings.FirstOrDefaultAsync();

        if (settings == null)
        {
            settings = new MessageTriggerSettings();
            _db.MessageTriggerSettings.Add(settings);
            await _db.SaveChangesAsync();
        }

        return settings;
    }

    public async Task SaveSettingsAsync(MessageTriggerSettings input)
    {
        var settings = await GetSettingsAsync();

        settings.Enabled = input.Enabled;
        settings.AllowSubscribers = input.AllowSubscribers;
        settings.AllowVips = input.AllowVips;
        settings.AllowModerators = input.AllowModerators;
        settings.AllowBroadcaster = input.AllowBroadcaster;
        settings.CooldownSeconds = Math.Clamp(input.CooldownSeconds, 0, 86400);

        await _db.SaveChangesAsync();
    }

    public async Task<string?> AddAsync(string? text, IFormFile? file)
    {
        text = text?.Trim();

        if (string.IsNullOrEmpty(text))
            return "Podaj treść wiadomości.";

        if (file == null || file.Length == 0)
            return "Wybierz plik dźwiękowy.";

        if (file.Length > MaxFileSizeBytes)
            return "Plik jest za duży (maksymalnie 10 MB).";

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

        if (!AllowedExtensions.Contains(extension))
            return $"Niedozwolony format pliku. Dozwolone: {string.Join(", ", AllowedExtensions)}.";

        if (await _db.MessageTriggers.AnyAsync(x => x.Text.ToLower() == text.ToLower()))
            return "Taka wiadomość już istnieje.";

        Directory.CreateDirectory(StoragePath);

        var storedName = $"{Guid.NewGuid():N}{extension}";

        await using (var stream = File.Create(Path.Combine(StoragePath, storedName)))
        {
            await file.CopyToAsync(stream);
        }

        _db.MessageTriggers.Add(new MessageTrigger
        {
            Text = text,
            FileName = storedName,
            OriginalFileName = Path.GetFileName(file.FileName)
        });

        await _db.SaveChangesAsync();

        return null;
    }

    public async Task SetVolumeAsync(int id, int volume)
    {
        var trigger = await _db.MessageTriggers.FindAsync(id);

        if (trigger == null)
            return;

        trigger.Volume = Math.Clamp(volume, 0, 100);
        await _db.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var trigger = await _db.MessageTriggers.FindAsync(id);

        if (trigger == null)
            return;

        _db.MessageTriggers.Remove(trigger);
        await _db.SaveChangesAsync();

        var path = Path.Combine(StoragePath, trigger.FileName);

        if (File.Exists(path))
            File.Delete(path);
    }
}
