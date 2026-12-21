using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class MessageTriggerSettingsModel : PageModel
{
    private readonly MessageTriggerService _service;

    [BindProperty]
    public MessageTriggerSettings Settings { get; set; } = new();

    [TempData]
    public bool Saved { get; set; }

    public MessageTriggerSettingsModel(MessageTriggerService service)
    {
        _service = service;
    }

    public async Task OnGetAsync()
    {
        Settings = await _service.GetSettingsAsync();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        await _service.SaveSettingsAsync(Settings);
        Saved = true;

        return RedirectToPage();
    }
}
