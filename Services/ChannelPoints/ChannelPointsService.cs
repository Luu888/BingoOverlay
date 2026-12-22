using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BingoOverlay.Services;

public record RewardInfo(string Id, string Title, int Cost, bool IsEnabled, string? BackgroundColor);

public record RewardsResult(List<RewardInfo> Rewards, string? Error);

public record RedemptionsResult(List<string> Names, string? Error);

public class ChannelPointsService
{
    private const string BaseUrl = "https://api.twitch.tv/helix/channel_points/custom_rewards";

    private readonly TwitchAuthService _authService;
    private readonly IHttpClientFactory _httpClientFactory;

    public ChannelPointsService(TwitchAuthService authService, IHttpClientFactory httpClientFactory)
    {
        _authService = authService;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<RewardsResult> GetRewardsAsync(CancellationToken ct = default)
    {
        var (response, error) = await GetAsync(
            auth => $"{BaseUrl}?broadcaster_id={auth.BroadcasterId}&only_manageable_rewards=false", ct);

        if (response == null)
            return new RewardsResult([], error);

        var (status, body) = response.Value;

        if (status != HttpStatusCode.OK)
            return new RewardsResult([], Describe(status, body, reading: "listy nagród"));

        var parsed = JsonSerializer.Deserialize<RewardsResponse>(body) ?? new RewardsResponse();

        var rewards = parsed.Data
            .Select(x => new RewardInfo(x.Id, x.Title, x.Cost, x.IsEnabled, x.BackgroundColor))
            .OrderBy(x => x.Cost)
            .ThenBy(x => x.Title)
            .ToList();

        return new RewardsResult(rewards, null);
    }

    /// <summary>
    /// Zwraca nick (display name) za każde nieodebrane wykupienie nagrody - nick powtarza się
    /// tyle razy, ile razy użytkownik wykupił nagrodę.
    /// </summary>
    public async Task<RedemptionsResult> GetUnfulfilledNamesAsync(string rewardId, CancellationToken ct = default)
    {
        var names = new List<string>();
        string? cursor = null;

        do
        {
            var after = cursor == null ? "" : $"&after={Uri.EscapeDataString(cursor)}";

            var (response, error) = await GetAsync(
                auth => $"{BaseUrl}/redemptions?broadcaster_id={auth.BroadcasterId}" +
                        $"&reward_id={Uri.EscapeDataString(rewardId)}&status=UNFULFILLED&first=50{after}", ct);

            if (response == null)
                return new RedemptionsResult([], error);

            var (status, body) = response.Value;

            if (status != HttpStatusCode.OK)
                return new RedemptionsResult([], Describe(status, body, reading: "wykupień nagrody"));

            var parsed = JsonSerializer.Deserialize<RedemptionsResponse>(body) ?? new RedemptionsResponse();

            names.AddRange(parsed.Data.Select(x => string.IsNullOrWhiteSpace(x.UserName) ? x.UserLogin : x.UserName));

            cursor = string.IsNullOrEmpty(parsed.Pagination?.Cursor) ? null : parsed.Pagination.Cursor;
        }
        while (cursor != null);

        return new RedemptionsResult(names, null);
    }

    private async Task<((HttpStatusCode Status, string Body)? Response, string? Error)> GetAsync(
        Func<Models.TwitchAuth, string> urlFactory, CancellationToken ct)
    {
        var auth = await _authService.GetValidAuthAsync();

        if (auth == null)
            return (null, "Brak połączenia z Twitch. Użyj przycisku „Połącz Twitch” w ustawieniach.");

        var credentials = await _authService.GetCredentialsAsync();

        using var request = new HttpRequestMessage(HttpMethod.Get, urlFactory(auth));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        request.Headers.Add("Client-Id", credentials.ClientId);

        using var response = await _httpClientFactory.CreateClient().SendAsync(request, ct);
        var body = await response.Content.ReadAsStringAsync(ct);

        return ((response.StatusCode, body), null);
    }

    private static string Describe(HttpStatusCode status, string body, string reading)
    {
        var message = "";

        try
        {
            message = JsonSerializer.Deserialize<ErrorResponse>(body)?.Message ?? "";
        }
        catch (JsonException)
        {
        }

        return status switch
        {
            HttpStatusCode.Unauthorized =>
                "Brak uprawnienia do nagród za punkty kanału. Połącz Twitch ponownie (⚙️ → „Połącz Twitch”), " +
                $"aby nadać zgodę channel:read:redemptions. ({message})",
            HttpStatusCode.Forbidden =>
                $"Twitch odmówił dostępu do {reading}. Wykupienia można pobrać tylko dla nagród utworzonych " +
                $"przez tę samą aplikację Twitch (Client ID); nagrody dodane ręcznie w panelu Twitcha są zablokowane. ({message})",
            _ => $"Błąd Twitch przy pobieraniu {reading}: {(int)status} {message}"
        };
    }

    private class ErrorResponse
    {
        [JsonPropertyName("message")]
        public string? Message { get; set; }
    }

    private class RewardsResponse
    {
        [JsonPropertyName("data")]
        public List<RewardDto> Data { get; set; } = [];
    }

    private class RewardDto
    {
        [JsonPropertyName("id")]
        public string Id { get; set; } = "";

        [JsonPropertyName("title")]
        public string Title { get; set; } = "";

        [JsonPropertyName("cost")]
        public int Cost { get; set; }

        [JsonPropertyName("is_enabled")]
        public bool IsEnabled { get; set; }

        [JsonPropertyName("background_color")]
        public string? BackgroundColor { get; set; }
    }

    private class RedemptionsResponse
    {
        [JsonPropertyName("data")]
        public List<RedemptionDto> Data { get; set; } = [];

        [JsonPropertyName("pagination")]
        public PaginationDto? Pagination { get; set; }
    }

    private class RedemptionDto
    {
        [JsonPropertyName("user_name")]
        public string UserName { get; set; } = "";

        [JsonPropertyName("user_login")]
        public string UserLogin { get; set; } = "";
    }

    private class PaginationDto
    {
        [JsonPropertyName("cursor")]
        public string? Cursor { get; set; }
    }
}
