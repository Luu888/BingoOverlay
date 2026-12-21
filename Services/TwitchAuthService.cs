using System.Text.Json;
using BingoOverlay.Data;
using BingoOverlay.Models;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public class TwitchAuthService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHttpClientFactory _httpClientFactory;

    public TwitchAuthService(
        IServiceScopeFactory scopeFactory,
        IHttpClientFactory httpClientFactory)
    {
        _scopeFactory = scopeFactory;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<TwitchCredentials> GetCredentialsAsync()
    {
        using var scope = _scopeFactory.CreateScope();

        return await scope.ServiceProvider
            .GetRequiredService<TwitchCredentialsService>()
            .GetAsync();
    }

    public async Task<TwitchAuth?> GetValidAuthAsync()
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<BingoDbContext>();

        var auth = await db.TwitchAuth.FirstOrDefaultAsync();

        if (auth == null)
            return null;

        if (auth.ExpiresAt > DateTime.UtcNow.AddMinutes(5))
            return auth;

        Console.WriteLine("Token Twitch wygasł - odświeżam");

        var credentials = await GetCredentialsAsync();

        var client = _httpClientFactory.CreateClient();

        var response = await client.PostAsync(
            "https://id.twitch.tv/oauth2/token",
            new FormUrlEncodedContent(
                new Dictionary<string, string>
                {
                    ["client_id"] = credentials.ClientId,
                    ["client_secret"] = credentials.ClientSecret,
                    ["grant_type"] = "refresh_token",
                    ["refresh_token"] = auth.RefreshToken
                }));

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine("Nie udało się odświeżyć tokena Twitch");

            return null;
        }

        var json = await response.Content.ReadAsStringAsync();
        var token = JsonSerializer.Deserialize<TwitchTokenResponse>(json);

        if (token == null)
            return null;

        auth.AccessToken = token.AccessToken;

        if (!string.IsNullOrEmpty(token.RefreshToken))
            auth.RefreshToken = token.RefreshToken;

        auth.ExpiresAt = DateTime.UtcNow.AddSeconds(token.ExpiresIn);

        await db.SaveChangesAsync();

        Console.WriteLine("Token Twitch odświeżony");

        return auth;
    }
}
