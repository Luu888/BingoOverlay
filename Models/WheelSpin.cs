namespace BingoOverlay.Models;

// Historia przechowuje nazwę i wynik jako tekst, więc przeżywa usunięcie koła i pól.
public class WheelSpin
{
    public int Id { get; set; }

    public string WheelName { get; set; } = string.Empty;

    public string Result { get; set; } = string.Empty;

    public DateTime SpunAt { get; set; }

    public int DurationMs { get; set; }
}
