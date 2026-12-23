namespace BingoOverlay.Models;

public class Wheel
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public List<WheelItem> Items { get; set; } = [];
}
