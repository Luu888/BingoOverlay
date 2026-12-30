using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class RaceSettingsModel : PageModel
{
    private readonly RaceService _raceService;

    public RaceSettings Settings { get; private set; } = new();

    public string? Error { get; private set; }

    public bool Saved { get; private set; }

    public RaceSettingsModel(RaceService raceService)
    {
        _raceService = raceService;
    }

    public async Task OnGetAsync()
    {
        Settings = await _raceService.GetSettingsAsync();
    }

    public async Task<IActionResult> OnPostRulesAsync(RaceSettings input) =>
        await ShowAsync(await _raceService.SaveRulesAsync(input));

    public async Task<IActionResult> OnPostLookAsync(RaceSettings input) =>
        await ShowAsync(await _raceService.SaveLookAsync(input));

    public async Task<IActionResult> OnPostResetLookAsync() =>
        await ShowAsync(await _raceService.SaveLookAsync(new RaceSettings()));

    private async Task<IActionResult> ShowAsync(string? error)
    {
        ModelState.Clear();
        Error = error;
        Saved = error == null;
        Settings = await _raceService.GetSettingsAsync();

        return Page();
    }
}
