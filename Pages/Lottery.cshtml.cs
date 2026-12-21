using System.Text.Json;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages;

public class LotteryModel : PageModel
{
    private readonly LotteryService _lotteryService;

    public string StateJson { get; private set; } = "null";

    public LotteryModel(LotteryService lotteryService)
    {
        _lotteryService = lotteryService;
    }

    public async Task OnGetAsync()
    {
        var state = await _lotteryService.GetStateAsync();

        StateJson = JsonSerializer.Serialize(state, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }
}
