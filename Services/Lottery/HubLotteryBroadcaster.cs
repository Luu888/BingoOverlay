using BingoOverlay.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BingoOverlay.Services;

public class HubLotteryBroadcaster : ILotteryBroadcaster
{
    private readonly IHubContext<BingoHub> _hub;

    public HubLotteryBroadcaster(IHubContext<BingoHub> hub)
    {
        _hub = hub;
    }

    public Task PublishAsync(LotteryState state) =>
        _hub.Clients.All.SendAsync("LotteryUpdated", state);
}
