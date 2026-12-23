namespace BingoOverlay.Models;

public class MessageTrigger
{
    public int Id { get; set; }

    public string Text { get; set; } = string.Empty;

    public string FileName { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    /// <summary>Głośność odtwarzania na nakładce w procentach (0-100).</summary>
    public int Volume { get; set; } = 100;
}
