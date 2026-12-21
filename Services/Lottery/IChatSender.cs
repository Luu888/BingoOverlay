namespace BingoOverlay.Services;

public interface IChatSender
{
    Task SendAsync(string message, CancellationToken cancellationToken = default);
}
