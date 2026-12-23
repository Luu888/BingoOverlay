using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class MessageTriggersModel : PageModel
{
    private readonly MessageTriggerService _service;

    public List<MessageTrigger> Triggers { get; private set; } = [];

    [TempData]
    public string? Error { get; set; }

    public MessageTriggersModel(MessageTriggerService service)
    {
        _service = service;
    }

    public async Task OnGetAsync()
    {
        Triggers = await _service.GetAllAsync();
    }

    public async Task<IActionResult> OnPostAddAsync(string? text, IFormFile? file)
    {
        Error = await _service.AddAsync(text, file);

        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostVolumeAsync(int id, int volume)
    {
        await _service.SetVolumeAsync(id, volume);

        return new NoContentResult();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        await _service.DeleteAsync(id);

        return RedirectToPage();
    }
}
