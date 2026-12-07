using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class CountdownModel : PageModel
{
    private readonly CountdownService _countdownService;

    public CountdownSettings Settings { get; private set; } = new();

    public CountdownModel(CountdownService countdownService)
    {
        _countdownService = countdownService;
    }

    public async Task OnGetAsync()
    {
        Settings = await _countdownService.GetAsync();
    }

    public async Task<IActionResult> OnPostSetCountdownDurationAsync(int minutes)
    {
        await _countdownService.SetDurationAsync(minutes);
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostStartCountdownAsync()
    {
        await _countdownService.StartAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostPauseCountdownAsync()
    {
        await _countdownService.PauseAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostResetCountdownAsync()
    {
        await _countdownService.ResetAsync();
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnPostSaveCountdownAppearanceAsync(
        string digitColor,
        string backgroundColor,
        bool transparentBackground)
    {
        await _countdownService.UpdateAppearanceAsync(digitColor, backgroundColor, transparentBackground);
        return new JsonResult(new { success = true });
    }
}
