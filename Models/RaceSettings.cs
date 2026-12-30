namespace BingoOverlay.Models;

public class RaceSettings
{
    public int Id { get; set; }

    public string Title { get; set; } = "Landrynkowy wyścig";

    public string JoinCommand { get; set; } = "!jade";

    public string BoostCommand { get; set; } = "!go";

    public bool BoostEnabled { get; set; } = true;

    public int BoostCooldownSeconds { get; set; } = 3;

    public int CooldownMinutes { get; set; } = 5;

    public bool StartSubscribers { get; set; } = true;

    public bool StartVips { get; set; } = true;

    public bool StartModerators { get; set; } = true;

    public int JoinSeconds { get; set; } = 30;

    public int RaceSeconds { get; set; } = 25;

    public int MaxRacers { get; set; } = 10;

    public bool AnnounceInChat { get; set; } = true;

    public string TrackColor { get; set; } = "#2b2138";

    public string StripeColor { get; set; } = "#ff8fd8";

    public string TextColor { get; set; } = "#ffffff";

    public string AccentColor { get; set; } = "#ffd866";

    public int Width { get; set; } = 900;
}
