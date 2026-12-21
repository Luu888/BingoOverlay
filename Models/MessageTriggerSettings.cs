namespace BingoOverlay.Models;

public class MessageTriggerSettings
{
    public int Id { get; set; }

    public bool Enabled { get; set; } = true;

    public bool AllowSubscribers { get; set; }

    public bool AllowVips { get; set; }

    public bool AllowModerators { get; set; } = true;

    public bool AllowBroadcaster { get; set; } = true;

    public int CooldownSeconds { get; set; } = 60;
}
