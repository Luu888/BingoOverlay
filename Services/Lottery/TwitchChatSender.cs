using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace BingoOverlay.Services;

public class TwitchChatSender : IChatSender
{
    private const string ChatMessagesUrl = "https://api.twitch.tv/helix/chat/messages";

    private readonly TwitchAuthService _authService;
    private readonly IHttpClientFactory _httpClientFactory;

    public TwitchChatSender(
        TwitchAuthService authService,
        IHttpClientFactory httpClientFactory)
    {
        _authService = authService;
        _httpClientFactory = httpClientFactory;
    }

    public async Task SendAsync(string message, CancellationToken cancellationToken = default)
    {
        var auth = await _authService.GetValidAuthAsync();

        if (auth == null)
        {
            Console.WriteLine("Czat Twitch: brak autoryzacji, wiadomość nie została wysłana");

            return;
        }

        var credentials = await _authService.GetCredentialsAsync();

        using var request = new HttpRequestMessage(HttpMethod.Post, ChatMessagesUrl)
        {
            Content = JsonContent.Create(new
            {
                broadcaster_id = auth.BroadcasterId,
                sender_id = auth.BroadcasterId,
                message
            })
        };

        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.AccessToken);
        request.Headers.Add("Client-Id", credentials.ClientId);

        var client = _httpClientFactory.CreateClient();

        using var response = await client.SendAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken);

            Console.WriteLine($"Czat Twitch: błąd wysyłki {(int)response.StatusCode}: {body}");
        }
    }
}
