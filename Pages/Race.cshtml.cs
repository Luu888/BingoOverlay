using System.Text.Json;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages;

public class RaceModel : PageModel
{
    private readonly RaceService _raceService;

    public string StateJson { get; private set; } = "null";

    public string AppearanceJson { get; private set; } = "null";

    public RaceModel(RaceService raceService)
    {
        _raceService = raceService;
    }

    public async Task OnGetAsync()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);

        StateJson = JsonSerializer.Serialize(_raceService.GetState(), options);
        AppearanceJson = JsonSerializer.Serialize(await _raceService.GetSettingsAsync(), options);
    }
}
