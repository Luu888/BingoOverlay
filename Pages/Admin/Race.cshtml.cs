using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class RaceModel : PageModel
{
    private readonly RaceService _raceService;

    public RaceState State { get; private set; } = null!;

    public RaceSettings Settings { get; private set; } = new();

    public RaceModel(RaceService raceService)
    {
        _raceService = raceService;
    }

    public async Task OnGetAsync()
    {
        State = _raceService.GetState();
        Settings = await _raceService.GetSettingsAsync();
    }

    public IActionResult OnGetState() => new JsonResult(_raceService.GetState());

    public async Task<IActionResult> OnPostStartAsync() => Result(await _raceService.StartAsync());

    public async Task<IActionResult> OnPostDemoAsync() => Result(await _raceService.StartAsync(demo: true));

    public async Task<IActionResult> OnPostCancelAsync() => Result(await _raceService.CancelAsync());

    private static JsonResult Result(string? error) =>
        new(new { success = error == null, error });
}
