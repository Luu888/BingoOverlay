namespace BingoOverlay.Models;

public class Race
{
    public int Id { get; set; }

    public DateTime FinishedAt { get; set; }

    public List<RaceParticipant> Participants { get; set; } = [];
}
