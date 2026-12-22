using System.Text.Json;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages;

public class LotteryModel : PageModel
{
    private readonly LotteryService _lotteryService;
    private readonly LotteryAppearanceService _appearanceService;

    public string StateJson { get; private set; } = "null";

    public string AppearanceCss { get; private set; } = string.Empty;

    public LotteryModel(LotteryService lotteryService, LotteryAppearanceService appearanceService)
    {
        _lotteryService = lotteryService;
        _appearanceService = appearanceService;
    }

    public async Task OnGetAsync()
    {
        var state = await _lotteryService.GetStateAsync();

        StateJson = JsonSerializer.Serialize(state, new JsonSerializerOptions(JsonSerializerDefaults.Web));
        AppearanceCss = LotteryAppearanceService.ToCss(await _appearanceService.GetAsync());
    }
}
