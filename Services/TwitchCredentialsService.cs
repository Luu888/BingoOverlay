using BingoOverlay.Data;
using BingoOverlay.Models;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public class TwitchCredentialsService
{
    private const string Placeholder = "XXXX";

    private readonly BingoDbContext _db;

    public TwitchCredentialsService(BingoDbContext db)
    {
        _db = db;
    }

    public async Task<TwitchCredentials> GetAsync() =>
        await _db.TwitchCredentials.FirstOrDefaultAsync() ?? new TwitchCredentials();

    public static bool IsConfigured(TwitchCredentials credentials) =>
        !string.IsNullOrWhiteSpace(credentials.ClientId)
        && !string.IsNullOrWhiteSpace(credentials.ClientSecret);

    public async Task SaveAsync(string? clientId, string? clientSecret)
    {
        var credentials = await _db.TwitchCredentials.FirstOrDefaultAsync();

        if (credentials == null)
        {
            credentials = new TwitchCredentials();
            _db.TwitchCredentials.Add(credentials);
        }

        credentials.ClientId = clientId?.Trim() ?? "";

        // Puste pole sekretu oznacza "bez zmian".
        if (!string.IsNullOrWhiteSpace(clientSecret))
            credentials.ClientSecret = clientSecret.Trim();

        await _db.SaveChangesAsync();
    }

    /// <summary>
    /// Jednorazowo przenosi dane z appsettings.json do bazy, jeśli baza jest jeszcze pusta.
    /// </summary>
    public async Task ImportFromConfigurationAsync(IConfiguration configuration)
    {
        if (await _db.TwitchCredentials.AnyAsync())
            return;

        var clientId = configuration["Twitch:ClientId"];
        var clientSecret = configuration["Twitch:ClientSecret"];

        if (string.IsNullOrWhiteSpace(clientId) || string.IsNullOrWhiteSpace(clientSecret)
            || clientId == Placeholder || clientSecret == Placeholder)
            return;

        _db.TwitchCredentials.Add(new TwitchCredentials
        {
            ClientId = clientId.Trim(),
            ClientSecret = clientSecret.Trim()
        });

        await _db.SaveChangesAsync();
    }
}
