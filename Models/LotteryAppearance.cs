namespace BingoOverlay.Models;

public class LotteryAppearance
{
    public int Id { get; set; }

    public string TicketColor { get; set; } = "#ff8fd8";

    public string TicketColorEnd { get; set; } = "#c99cff";

    public string WinnerColor { get; set; } = "#7dffb2";

    public string WinnerColorEnd { get; set; } = "#32d583";

    public string TextColor { get; set; } = "#18121f";

    public string StubColor { get; set; } = "#fff3fb";

    public int StubOpacity { get; set; } = 55;
}
