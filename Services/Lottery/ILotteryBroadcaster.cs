namespace BingoOverlay.Services;

public interface ILotteryBroadcaster
{
    Task PublishAsync(LotteryState state);
}
