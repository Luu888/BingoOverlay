namespace BingoOverlay.Models;

public class WheelAppearance
{
    public int Id { get; set; }

    public string Color1 { get; set; } = "#ff8fd8";

    public string Color2 { get; set; } = "#c99cff";

    public string Color3 { get; set; } = "#7dd8ff";

    public string Color4 { get; set; } = "#7dffb2";

    public string TextColor { get; set; } = "#18121f";

    public string RimColor { get; set; } = "#2b2138";

    public string PointerColor { get; set; } = "#ffd866";

    public int Size { get; set; } = 520;

    public int SpinSeconds { get; set; } = 6;
}
