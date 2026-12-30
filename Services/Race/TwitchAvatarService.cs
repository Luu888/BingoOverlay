using System.Net.Http.Headers;
using System.Text.Json;

namespace BingoOverlay.Services;

public class TwitchAvatarService
{
    private readonly TwitchAuthService _authService;
    private readonly IHttpClientFactory _httpClientFactory;

    public TwitchAvatarService(TwitchAuthService authService, IHttpClientFactory httpClientFactory)
    {
        _authService = authService;
        _httpClientFactory = httpClientFactory;
    }

    public async Task<Dictionary<string, string>> GetAsync(IReadOnlyList<string> userIds)
    {
        var avatars = new Dictionary<string, string>();
        var auth = await _authService.GetValidAuthAsync();

        if (auth == null || userIds.Count == 0)
            return avatars;

        var credentials = await _authService.GetCredentialsAsync();
        var query = string.Join('&', userIds.Take(100).Select(x => $"id={Uri.EscapeDataString(x)}"));

        using var request = new HttpRequestMessage(HttpMethod.Get, $"https://api.twitch.tv/helix/users?{query}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        request.Headers.Add("Client-Id", credentials.ClientId);

        using var response = await _httpClientFactory.CreateClient().SendAsync(request);

        if (!response.IsSuccessStatusCode)
            return avatars;

        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        foreach (var user in document.RootElement.GetProperty("data").EnumerateArray())
        {
            var id = user.GetProperty("id").GetString();
            var url = user.GetProperty("profile_image_url").GetString();

            if (id != null && !string.IsNullOrEmpty(url))
                avatars[id] = url;
        }

        return avatars;
    }
}
