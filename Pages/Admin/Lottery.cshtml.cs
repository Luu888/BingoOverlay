using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class LotteryModel : PageModel
{
    private readonly LotteryService _lotteryService;
    private readonly LotteryAppearanceService _appearanceService;

    public List<Lottery> Lotteries { get; private set; } = [];

    public List<LotteryRun> History { get; private set; } = [];

    public List<LotteryEntryView> Entries { get; private set; } = [];

    public LotteryState State { get; private set; } = LotteryState.Idle;

    public LotteryAppearance Appearance { get; private set; } = new();

    public LotteryModel(LotteryService lotteryService, LotteryAppearanceService appearanceService)
    {
        _lotteryService = lotteryService;
        _appearanceService = appearanceService;
    }

    public async Task OnGetAsync()
    {
        Lotteries = await _lotteryService.GetAllAsync();
        History = await _lotteryService.GetHistoryAsync();
        State = await _lotteryService.GetStateAsync();
        Entries = await _lotteryService.GetEntriesAsync();
        Appearance = await _appearanceService.GetAsync();
    }

    public async Task<IActionResult> OnGetStateAsync() =>
        new JsonResult(await _lotteryService.GetStateAsync());

    public async Task<IActionResult> OnGetEntriesAsync() =>
        new JsonResult(await _lotteryService.GetEntriesAsync());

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

    public async Task<IActionResult> OnPostCloseEntriesAsync() =>
        Result(await _lotteryService.CloseEntriesAsync());

    public async Task<IActionResult> OnPostRedrawAsync(int id) =>
        Result(await _lotteryService.RedrawAsync(id));

    public async Task<IActionResult> OnPostCancelAsync()
    {
        var cancelled = await _lotteryService.CancelAsync();

        return Result(cancelled ? null : "Żadne losowanie nie trwa.");
    }

    public async Task<IActionResult> OnPostSaveAppearanceAsync(
        string? ticketColor,
        string? ticketColorEnd,
        string? winnerColor,
        string? winnerColorEnd,
        string? textColor,
        string? stubColor,
        int stubOpacity)
    {
        var error = await _appearanceService.SaveAsync(new LotteryAppearance
        {
            TicketColor = ticketColor ?? string.Empty,
            TicketColorEnd = ticketColorEnd ?? string.Empty,
            WinnerColor = winnerColor ?? string.Empty,
            WinnerColorEnd = winnerColorEnd ?? string.Empty,
            TextColor = textColor ?? string.Empty,
            StubColor = stubColor ?? string.Empty,
            StubOpacity = stubOpacity
        });

        return Result(error);
    }

    public async Task<IActionResult> OnPostResetAppearanceAsync()
    {
        await _appearanceService.ResetAsync();

        return Result(null);
    }

    private static JsonResult Result(string? error) =>
        new(new { success = error == null, error });
}
