using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class LotteryModel : PageModel
{
    private readonly LotteryService _lotteryService;

    public List<Lottery> Lotteries { get; private set; } = [];

    public List<LotteryRun> History { get; private set; } = [];

    public LotteryState State { get; private set; } = LotteryState.Idle;

    public LotteryModel(LotteryService lotteryService)
    {
        _lotteryService = lotteryService;
    }

    public async Task OnGetAsync()
    {
        Lotteries = await _lotteryService.GetAllAsync();
        History = await _lotteryService.GetHistoryAsync();
        State = await _lotteryService.GetStateAsync();
    }

    public async Task<IActionResult> OnGetStateAsync() =>
        new JsonResult(await _lotteryService.GetStateAsync());

    public async Task<IActionResult> OnPostSaveAsync(
        int id,
        string? name,
        string? command,
        int subscriberMultiplier,
        int winnerCount,
        int timerSeconds,
        bool isDefault)
    {
        var error = await _lotteryService.SaveAsync(new Lottery
        {
            Id = id,
            Name = name ?? string.Empty,
            Command = command ?? string.Empty,
            SubscriberMultiplier = subscriberMultiplier,
            WinnerCount = winnerCount,
            TimerSeconds = timerSeconds,
            IsDefault = isDefault
        });

        return Result(error);
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id) =>
        Result(await _lotteryService.DeleteAsync(id));

    public async Task<IActionResult> OnPostSetDefaultAsync(int id)
    {
        await _lotteryService.SetDefaultAsync(id);

        return Result(null);
    }

    public async Task<IActionResult> OnPostStartAsync(int id) =>
        Result(await _lotteryService.StartAsync(id));

    public async Task<IActionResult> OnPostDrawAsync()
    {
        var run = await _lotteryService.DrawAsync();

        return Result(run == null ? "Żadne losowanie nie trwa." : null);
    }

    public async Task<IActionResult> OnPostCancelAsync()
    {
        var cancelled = await _lotteryService.CancelAsync();

        return Result(cancelled ? null : "Żadne losowanie nie trwa.");
    }

    private static JsonResult Result(string? error) =>
        new(new { success = error == null, error });
}
