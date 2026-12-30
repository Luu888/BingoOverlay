using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class RaceRankingModel : PageModel
{
    private readonly RaceService _raceService;

    public List<RankingRow> Ranking { get; private set; } = [];

    public List<RaceSummary> History { get; private set; } = [];

    public RaceRankingModel(RaceService raceService)
    {
        _raceService = raceService;
    }

    public async Task OnGetAsync()
    {
        Ranking = await _raceService.GetRankingAsync();
        History = await _raceService.GetHistoryAsync();
    }

    public async Task<IActionResult> OnPostResetAsync()
    {
        await _raceService.ResetRankingAsync();

        return RedirectToPage();
    }
}
