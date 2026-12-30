namespace BingoOverlay.Models;

public class RaceParticipant
{
    public int Id { get; set; }

    public int RaceId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Place { get; set; }
}
