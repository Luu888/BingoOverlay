namespace BingoOverlay.Services;

public interface IWheelBroadcaster
{
    Task PublishAsync(WheelState state);
}
