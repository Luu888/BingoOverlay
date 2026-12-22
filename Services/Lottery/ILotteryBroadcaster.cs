namespace BingoOverlay.Services;

public interface ILotteryBroadcaster
{
    Task PublishAsync(LotteryState state);

    Task PublishEntryAsync(LotteryEntryView entry, int total);
}
