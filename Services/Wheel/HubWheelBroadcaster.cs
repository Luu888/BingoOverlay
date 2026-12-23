using BingoOverlay.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace BingoOverlay.Services;

public class HubWheelBroadcaster : IWheelBroadcaster
{
    private readonly IHubContext<BingoHub> _hub;

    public HubWheelBroadcaster(IHubContext<BingoHub> hub)
    {
        _hub = hub;
    }

    public Task PublishAsync(WheelState state) =>
        _hub.Clients.All.SendAsync("WheelUpdated", state);
}
