using BingoOverlay.Data;
using BingoOverlay.Hubs;
using BingoOverlay.Models;
using BingoOverlay.Models.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;

namespace BingoOverlay.Services;

public class TwitchEventSubService : BackgroundService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<BingoHub> _hubContext;
    private readonly TwitchAuthService _authService;
    private readonly Dictionary<int, DateTime> _triggerCooldowns = [];
    private static readonly TimeSpan SoundsCommandCooldown = TimeSpan.FromSeconds(30);
    private DateTime _lastSoundsCommand = DateTime.MinValue;

    public TwitchEventSubService(
        IHttpClientFactory httpClientFactory,
        IServiceScopeFactory scopeFactory,
        IHubContext<BingoHub> hubContext,
        TwitchAuthService authService)
    {
        _authService = authService;
        _httpClientFactory = httpClientFactory;
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
    }

    private const int MaxEventSubMessageBytes = 1024 * 1024;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _ = HideOverlayLoop(stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await IsTwitchAuthorizedAsync())
            {
                Console.WriteLine("Twitch nie jest jeszcze podłączony");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);

                continue;
            }

            try
            {
                await RunEventSubAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"EventSub error: {ex.Message}");

                await Task.Delay(TimeSpan.FromSeconds(10), stoppingToken);
            }
        }
    }

    private async Task HandleNotificationAsync(JsonDocument document, CancellationToken cancellationToken)
    {
        var root = document.RootElement;

        var subscriptionType =
            root.GetProperty("metadata")
            .GetProperty("subscription_type")
            .GetString();

        if (subscriptionType != "channel.chat.message")
            return;

        var eventData =
            root.GetProperty("payload")
            .GetProperty("event");

        var badges = eventData.GetProperty("badges");
        var permission = GetUserPermission(badges);

        var message =
            eventData
            .GetProperty("message")
            .GetProperty("text")
            .GetString();

        Console.WriteLine($"CHAT: {message}");

        await HandleMessageTriggerAsync(message, badges);

        await HandleLotteryAsync(message, eventData, badges, permission);

        await HandleWheelAsync(message, permission);

        await HandleRaceAsync(message, eventData, badges);

        var hasPermission = await IsAllowedUserAsync(badges);

        if (!hasPermission)
        {
            Console.WriteLine("Brak uprawnień do komendy");

            return;
        }

        if (string.IsNullOrWhiteSpace(message))
            return;

        if (message.Equals("!bingoreset", StringComparison.OrdinalIgnoreCase))
        {
            if (permission != TwitchUserPermission.Broadcaster)
            {
                Console.WriteLine("Brak uprawnień do resetu");
                return;
            }

            await UpdateOverlayActivityAsync();
            await HandleBingoResetAsync(cancellationToken);

            return;
        }

        if (message.Equals("!bingostatus", StringComparison.OrdinalIgnoreCase))
        {
            await UpdateOverlayActivityAsync();

            return;
        }

        if (message.Equals("!bingolosuj", StringComparison.OrdinalIgnoreCase))
        {
            if (permission != TwitchUserPermission.Broadcaster)
            {
                Console.WriteLine("Brak uprawnień do losowania bingo");
                return;
            }

            await UpdateOverlayActivityAsync();
            await HandleBingoShuffleAsync(cancellationToken);

            return;
        }

        if (message.StartsWith("!bingo ", StringComparison.OrdinalIgnoreCase))
        {
            if (permission == TwitchUserPermission.None)
            {
                Console.WriteLine("Widz próbował użyć bingo");
                return;
            }

            await UpdateOverlayActivityAsync();
            await HandleBingoCommandAsync(message, cancellationToken);

            return;
        }
    }

    private async Task HandleWheelAsync(string? message, TwitchUserPermission permission)
    {
        if (permission != TwitchUserPermission.Broadcaster
            || !WheelCommandParser.TryParse(message, out var wheelName))
            return;

        try
        {
            using var scope = _scopeFactory.CreateScope();

            var error = await scope.ServiceProvider.GetRequiredService<WheelService>().SpinAsync(wheelName);

            if (error != null)
                await scope.ServiceProvider.GetRequiredService<IChatSender>().SendAsync(error);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Wheel chat error: {ex.Message}");
        }
    }

    private async Task HandleRaceAsync(
        string? message,
        JsonElement eventData,
        JsonElement badges)
    {
        if (message == null || !message.TrimStart().StartsWith('!'))
            return;

        try
        {
            var chatterId = eventData.GetProperty("chatter_user_id").GetString() ?? string.Empty;
            var chatterName = eventData.GetProperty("chatter_user_name").GetString() ?? chatterId;

            using var scope = _scopeFactory.CreateScope();

            var roles = badges.EnumerateArray()
                .Select(x => x.GetProperty("set_id").GetString())
                .ToHashSet();

            var chatter = new RaceChatter(
                chatterId,
                chatterName,
                roles.Contains("broadcaster"),
                roles.Contains("moderator"),
                roles.Contains("vip"),
                roles.Contains("subscriber") || roles.Contains("founder"));

            await RaceChatRouter.HandleAsync(
                message,
                chatter,
                scope.ServiceProvider.GetRequiredService<RaceRuntime>(),
                scope.ServiceProvider.GetRequiredService<RaceService>(),
                scope.ServiceProvider.GetRequiredService<IChatSender>(),
                DateTime.UtcNow);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Race chat error: {ex.Message}");
        }
    }

    private async Task HandleLotteryAsync(
        string? message,
        JsonElement eventData,
        JsonElement badges,
        TwitchUserPermission permission)
    {
        if (message == null || !message.TrimStart().StartsWith('!'))
            return;

        try
        {
            var isSubscriber = false;

            foreach (var badge in badges.EnumerateArray())
            {
                var setId = badge.GetProperty("set_id").GetString();

                if (setId is "subscriber" or "founder")
                    isSubscriber = true;
            }

            var chatterId = eventData.GetProperty("chatter_user_id").GetString() ?? string.Empty;
            var chatterName = eventData.GetProperty("chatter_user_name").GetString() ?? chatterId;

            using var scope = _scopeFactory.CreateScope();

            await LotteryChatRouter.HandleAsync(
                message,
                chatterId,
                chatterName,
                permission == TwitchUserPermission.Broadcaster,
                isSubscriber,
                scope.ServiceProvider.GetRequiredService<LotteryRuntime>(),
                scope.ServiceProvider.GetRequiredService<LotteryService>(),
                scope.ServiceProvider.GetRequiredService<IChatSender>());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lottery chat error: {ex.Message}");
        }
    }

    private async Task HandleMessageTriggerAsync(string? message, JsonElement badges)
    {
        var text = message?.Trim();

        if (string.IsNullOrEmpty(text))
            return;

        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider.GetRequiredService<BingoDbContext>();

        var settings = await db.MessageTriggerSettings.FirstOrDefaultAsync();

        if (settings is not { Enabled: true })
            return;

        var allowed = false;

        foreach (var badge in badges.EnumerateArray())
        {
            allowed |= badge.GetProperty("set_id").GetString() switch
            {
                "broadcaster" => settings.AllowBroadcaster,
                "moderator" => settings.AllowModerators,
                "vip" => settings.AllowVips,
                "subscriber" or "founder" => settings.AllowSubscribers,
                _ => false
            };
        }

        if (!allowed)
            return;

        if (text.Equals(SoundsCommand.Name, StringComparison.OrdinalIgnoreCase))
        {
            await HandleSoundsCommandAsync(db, scope.ServiceProvider.GetRequiredService<IChatSender>());
            return;
        }

        var trigger = (await db.MessageTriggers.ToListAsync())
            .FirstOrDefault(x => x.Text.Equals(text, StringComparison.OrdinalIgnoreCase));

        if (trigger == null)
            return;

        var now = DateTime.UtcNow;

        lock (_triggerCooldowns)
        {
            if (_triggerCooldowns.TryGetValue(trigger.Id, out var last) &&
                now < last.AddSeconds(settings.CooldownSeconds))
            {
                return;
            }

            _triggerCooldowns[trigger.Id] = now;
        }

        Console.WriteLine($"Aktywator wiadomości: {trigger.Text}");

        await _hubContext.Clients.All.SendAsync(
            "PlayMessageSound",
            $"{MessageTriggerService.UrlPrefix}{trigger.FileName}",
            trigger.Volume);
    }

    private async Task HandleSoundsCommandAsync(BingoDbContext db, IChatSender chat)
    {
        var now = DateTime.UtcNow;

        if (now < _lastSoundsCommand + SoundsCommandCooldown)
            return;

        try
        {
            var names = await db.MessageTriggers
                .OrderBy(x => x.Id)
                .Select(x => x.Text)
                .ToListAsync();

            var messages = SoundsCommand.BuildMessages(names);

            if (messages.Count == 0)
                return;

            _lastSoundsCommand = now;

            foreach (var chatMessage in messages)
                await chat.SendAsync(chatMessage);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Sounds command error: {ex.Message}");
        }
    }

    private async Task HandleBingoShuffleAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Losuję bingo");

        using var scope = _scopeFactory.CreateScope();

        var bingoService = scope.ServiceProvider
            .GetRequiredService<BingoService>();

        await bingoService.ShuffleAsync();
    }

    private async Task CreateChatSubscriptionAsync(string sessionId, CancellationToken cancellationToken)
    {
        var auth = await GetValidTwitchAuthAsync();

        if (auth == null)
        {
            Console.WriteLine("Brak autoryzacji Twitch");

            return;
        }

        var client = _httpClientFactory.CreateClient();

        client.DefaultRequestHeaders.Add("Authorization",$"Bearer {auth.AccessToken}");

        var credentials = await GetCredentialsAsync();

        client.DefaultRequestHeaders.Add("Client-Id", credentials.ClientId);

        var body = new
        {
            type = "channel.chat.message",

            version = "1",

            condition = new
            {
                broadcaster_user_id = auth.BroadcasterId,

                user_id = auth.BroadcasterId
            },

            transport = new
            {
                method = "websocket",

                session_id = sessionId
            }
        };

        var response = await client.PostAsJsonAsync("https://api.twitch.tv/helix/eventsub/subscriptions", body, cancellationToken);

        var content =await response.Content.ReadAsStringAsync(cancellationToken);

        Console.WriteLine("Subskrypcja Twitch:");

        Console.WriteLine(content);

        if (!response.IsSuccessStatusCode)
        {
            Console.WriteLine(
                $"Błąd EventSub: {content}");

            return;
        }

        response.EnsureSuccessStatusCode();
    }

    private async Task HandleBingoCommandAsync(string message, CancellationToken cancellationToken)
    {
        var args = message["!bingo".Length..]
            .Split([',', ' '], StringSplitOptions.RemoveEmptyEntries);

        if (args.Length == 0)
            return;

        var positions = new HashSet<int>();

        foreach (var arg in args)
        {
            if (!int.TryParse(arg, out var tileNumber) || tileNumber < 1 || tileNumber > 25)
                return;

            positions.Add(tileNumber);
        }

        Console.WriteLine($"Aktywuję kafelki {string.Join(",", positions)}");

        using var scope = _scopeFactory.CreateScope();

        var bingoService = scope.ServiceProvider.GetRequiredService<BingoService>();

        await bingoService.ToggleTilesByPositionAsync(positions);
    }

    private async Task HandleBingoResetAsync(CancellationToken cancellationToken)
    {
        Console.WriteLine("Reset bingo");
        using var scope = _scopeFactory.CreateScope();

        var bingoService = scope.ServiceProvider.GetRequiredService<BingoService>();

        await bingoService.ResetAsync();
    }

    private async Task<bool> IsAllowedUserAsync(JsonElement badges)
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<BingoDbContext>();

        var isModeratorAllowed = await db.Settings
            .AnyAsync(x => x.AllowModerators);

        var isVipAllowed = await db.Settings
            .AnyAsync(x => x.AllowVips);

        foreach (var badge in badges.EnumerateArray())
        {
            var setId = badge.GetProperty("set_id").GetString();

            if (setId == TwitchUserPermission.Broadcaster.ToFriendlyString() || (setId == TwitchUserPermission.Moderator.ToFriendlyString() && isModeratorAllowed) || (setId == TwitchUserPermission.Vip.ToFriendlyString() && isVipAllowed))
                return true;
        }

        return false;
    }

    private static TwitchUserPermission GetUserPermission(JsonElement badges)
    {
        foreach (var badge in badges.EnumerateArray())
        {
            var setId = badge
                .GetProperty("set_id")
                .GetString();

            if (setId == TwitchUserPermission.Broadcaster.ToFriendlyString())
            {
                return TwitchUserPermission.Broadcaster;
            }

            if (setId == TwitchUserPermission.Moderator.ToFriendlyString())
            {
                return TwitchUserPermission.Moderator;
            }

            if (setId == TwitchUserPermission.Vip.ToFriendlyString())
                return TwitchUserPermission.Vip;
        }

        return TwitchUserPermission.None;
    }

    private Task<TwitchCredentials> GetCredentialsAsync() => _authService.GetCredentialsAsync();

    private async Task<bool> IsTwitchAuthorizedAsync()
    {
        var auth = await GetValidTwitchAuthAsync();

        return auth != null;
    }

    private async Task RunEventSubAsync(CancellationToken stoppingToken)
    {
        using var socket = new ClientWebSocket();

        await socket.ConnectAsync(new Uri("wss://eventsub.wss.twitch.tv/ws"), stoppingToken);

        Console.WriteLine("Połączono z Twitch EventSub");

        var buffer = new byte[8192];
        using var message = new MemoryStream();

        while (!stoppingToken.IsCancellationRequested)
        {
            message.SetLength(0);

            WebSocketReceiveResult result;

            do
            {
                result = await socket.ReceiveAsync(buffer, stoppingToken);

                if (result.MessageType == WebSocketMessageType.Close)
                {
                    Console.WriteLine("Twitch EventSub zamknął połączenie");

                    return;
                }

                if (message.Length + result.Count > MaxEventSubMessageBytes)
                    throw new InvalidOperationException("Wiadomość EventSub jest zbyt duża.");

                message.Write(buffer, 0, result.Count);
            }
            while (!result.EndOfMessage);

            var json = Encoding.UTF8.GetString(message.GetBuffer(), 0, (int)message.Length);

            Console.WriteLine(json);

            using var document = JsonDocument.Parse(json);

            var messageType =
                document.RootElement
                .GetProperty("metadata")
                .GetProperty("message_type")
                .GetString();

            if (messageType == "session_welcome")
            {
                var sessionId =
                    document.RootElement
                    .GetProperty("payload")
                    .GetProperty("session")
                    .GetProperty("id")
                    .GetString();


                Console.WriteLine(
                    $"Session ID: {sessionId}");


                await CreateChatSubscriptionAsync(sessionId!, stoppingToken);
            }

            if (messageType == "notification")
            {
                await HandleNotificationAsync(document, stoppingToken);
            }
        }
    }

    private async Task UpdateOverlayActivityAsync()
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<BingoDbContext>();


        var settings = await db.Settings.FirstAsync();


        settings.IsOverlayVisible = true;
        settings.LastOverlayActivity = DateTime.UtcNow;


        await db.SaveChangesAsync();

        await SetOverlayVisibilityAsync(true);
    }

    private async Task HideOverlayLoop(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                await HideOverlayTickAsync();
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                // Pojedynczy błąd (np. zablokowana baza) nie może zatrzymać pętli na stałe.
                Console.WriteLine($"HideOverlayLoop error: {ex.Message}");
            }

            try
            {
                await Task.Delay(
                    TimeSpan.FromSeconds(5),
                    token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task HideOverlayTickAsync()
    {
        using var scope = _scopeFactory.CreateScope();

        var db = scope.ServiceProvider
            .GetRequiredService<BingoDbContext>();

        var settings = await db.Settings.FirstAsync();

        if (!settings.HideOverlayAfterTime)
        {
            if (!settings.IsOverlayVisible)
            {
                settings.IsOverlayVisible = true;

                await db.SaveChangesAsync();

                await SetOverlayVisibilityAsync(true);
            }
        }
        else
        {
            var hideTime =
                settings.LastOverlayActivity
                .AddSeconds(settings.HideOverlaySeconds);

            if (DateTime.UtcNow > hideTime &&
                settings.IsOverlayVisible)
            {
                settings.IsOverlayVisible = false;

                await db.SaveChangesAsync();

                await SetOverlayVisibilityAsync(false);

                Console.WriteLine("Overlay ukryty");
            }
        }
    }

    private async Task SetOverlayVisibilityAsync(bool visible)
    {
        await _hubContext.Clients.All.SendAsync(
            "OverlayVisibilityChanged",
            new
            {
                type = "overlayVisibility",
                visible
            });
    }


    private Task<TwitchAuth?> GetValidTwitchAuthAsync() => _authService.GetValidAuthAsync();
}
