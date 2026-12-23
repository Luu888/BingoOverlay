using System.Text.Json;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages;

public class WheelModel : PageModel
{
    private readonly WheelService _wheelService;
    private readonly WheelAppearanceService _appearanceService;

    public string StateJson { get; private set; } = "null";

    public string AppearanceJson { get; private set; } = "null";

    public WheelModel(WheelService wheelService, WheelAppearanceService appearanceService)
    {
        _wheelService = wheelService;
        _appearanceService = appearanceService;
    }

    public async Task OnGetAsync()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        StateJson = JsonSerializer.Serialize(await _wheelService.GetStateAsync(), options);
        AppearanceJson = JsonSerializer.Serialize(await _appearanceService.GetAsync(), options);
    }
}
