using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class WheelModel : PageModel
{
    private readonly WheelService _wheelService;
    private readonly WheelAppearanceService _appearanceService;

    public WheelState State { get; private set; } = null!;

    public WheelAppearance Appearance { get; private set; } = new();

    public WheelSettings Settings { get; private set; } = new();

    private readonly ChannelPointsService _channelPoints;

    public WheelModel(
        WheelService wheelService,
        WheelAppearanceService appearanceService,
        ChannelPointsService channelPoints)
    {
        _channelPoints = channelPoints;
        _wheelService = wheelService;
        _appearanceService = appearanceService;
    }

    public async Task OnGetAsync()
    {
        State = await _wheelService.GetStateAsync();
        Appearance = await _appearanceService.GetAsync();
        Settings = await _wheelService.GetSettingsAsync();
    }

    public async Task<IActionResult> OnPostSetAnnounceAsync(bool announce)
    {
        await _wheelService.SetAnnounceInChatAsync(announce);

        return Result(null);
    }

    public async Task<IActionResult> OnGetRewardsAsync()
    {
        var result = await _channelPoints.GetRewardsAsync();

        return new JsonResult(new { rewards = result.Rewards, error = result.Error });
    }

    // Tylko odczyt: wykupienia zostają w kolejce Twitcha jako nieukończone.
    public async Task<IActionResult> OnGetRedemptionsAsync(string rewardId)
    {
        var result = await _channelPoints.GetUnfulfilledNamesAsync(rewardId);

        return new JsonResult(new { names = result.Names, error = result.Error });
    }

    public async Task<IActionResult> OnPostCreateFromListAsync(string? name, string? text) =>
        Result(await _wheelService.CreateWheelFromListAsync(name, text));

    public async Task<IActionResult> OnGetStateAsync() =>
        new JsonResult(await _wheelService.GetStateAsync());

    public async Task<IActionResult> OnGetHistoryAsync() =>
        new JsonResult((await _wheelService.GetHistoryAsync()).Select(x => new
        {
            date = DateTime.SpecifyKind(x.SpunAt, DateTimeKind.Utc).ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
            wheel = x.WheelName,
            result = x.Result
        }));

    public async Task<IActionResult> OnPostRemoveValueAsync(int wheelId, string? value)
    {
        await _wheelService.RemoveValueAsync(wheelId, value);

        return Result(null);
    }

    public async Task<IActionResult> OnPostSpinAsync(string? name) =>
        Result(await _wheelService.SpinAsync(name));

    public async Task<IActionResult> OnPostCreateAsync(string? name) =>
        Result(await _wheelService.CreateWheelAsync(name));

    public async Task<IActionResult> OnPostRenameAsync(int id, string? name) =>
        Result(await _wheelService.RenameWheelAsync(id, name));

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        Result(await _wheelService.DeleteWheelAsync(id));

    public async Task<IActionResult> OnPostSelectAsync(int id) =>
        Result(await _wheelService.SelectWheelAsync(id));

    public async Task<IActionResult> OnPostAddItemsAsync(int id, string? text) =>
        Result(await _wheelService.AddItemsAsync(id, text));

    public async Task<IActionResult> OnPostRemoveItemAsync(int id)
    {
        await _wheelService.RemoveItemAsync(id);

        return Result(null);
    }

    public async Task<IActionResult> OnPostSetVisibleAsync(bool visible)
    {
        await _wheelService.SetVisibleAsync(visible);

        return Result(null);
    }

    public async Task<IActionResult> OnPostSaveAppearanceAsync(WheelAppearance appearance) =>
        Result(await _appearanceService.SaveAsync(appearance));

    public async Task<IActionResult> OnPostResetAppearanceAsync() =>
        Result(await _appearanceService.ResetAsync());

    private static JsonResult Result(string? error) =>
        new(new { success = error == null, error });
}
