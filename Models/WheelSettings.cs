namespace BingoOverlay.Models;

public class WheelSettings
{
    public int Id { get; set; }

    public int? ActiveWheelId { get; set; }

    public bool IsVisible { get; set; } = true;

    public bool AnnounceInChat { get; set; } = true;
}
