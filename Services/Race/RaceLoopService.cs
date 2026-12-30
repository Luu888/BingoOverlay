using BingoOverlay.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BingoOverlay.Services;

public class RaceLoopService : BackgroundService
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(200);

    private readonly RaceRuntime _runtime;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<BingoHub> _hub;
    private readonly IChatSender _chat;
    private readonly TwitchAvatarService _avatars;
    private readonly TimeProvider _time;

    public RaceLoopService(
        RaceRuntime runtime,
        IServiceScopeFactory scopeFactory,
        IHubContext<BingoHub> hub,
        IChatSender chat,
        TwitchAvatarService avatars,
        TimeProvider time)
    {
        _runtime = runtime;
        _scopeFactory = scopeFactory;
        _hub = hub;
        _chat = chat;
        _avatars = avatars;
        _time = time;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Step);

        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await StepAsync(stoppingToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    Console.WriteLine($"Race loop error: {ex.Message}");
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task StepAsync(CancellationToken cancellationToken)
    {
        var tick = _runtime.Tick(_time.GetUtcNow().UtcDateTime);

        if (tick == null)
            return;

        await _hub.Clients.All.SendAsync("RaceUpdated", tick.State, cancellationToken);

        if (tick.AvatarUserIds != null)
            _ = LoadAvatarsAsync(tick.AvatarUserIds);

        if (tick.Aborted && tick.Announce)
            _ = SayAsync("🍬 Nikt nie stanął na starcie. Wyścig odwołany.");

        if (tick.Results == null)
            return;

        if (tick.Results.Count > 1)
        {
            using var scope = _scopeFactory.CreateScope();

            await scope.ServiceProvider.GetRequiredService<RaceService>().SaveResultsAsync(tick.Results);
        }

        if (tick.Announce)
        {
            var medals = new[] { "🥇", "🥈", "🥉" };
            var podium = tick.Results.Take(3).Select((x, i) => $"{medals[i]} {x.Name}");

            _ = SayAsync($"🍬 Meta! {string.Join("  ", podium)}");
        }
    }

    private async Task LoadAvatarsAsync(IReadOnlyList<string> userIds)
    {
        try
        {
            _runtime.SetAvatars(await _avatars.GetAsync(userIds));
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Race avatar error: {ex.Message}");
        }
    }

    private async Task SayAsync(string message)
    {
        try
        {
            await _chat.SendAsync(message);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Race chat error: {ex.Message}");
        }
    }
}
