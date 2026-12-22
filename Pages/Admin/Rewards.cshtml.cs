using BingoOverlay.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace BingoOverlay.Pages.Admin;

public class RewardsModel : PageModel
{
    private readonly ChannelPointsService _channelPoints;

    public List<RewardInfo> Rewards { get; private set; } = [];

    public string? Error { get; private set; }

    public RewardsModel(ChannelPointsService channelPoints)
    {
        _channelPoints = channelPoints;
    }

    public async Task OnGetAsync()
    {
        var result = await _channelPoints.GetRewardsAsync();

        Rewards = result.Rewards;
        Error = result.Error;
    }

    public async Task<IActionResult> OnGetRedemptionsAsync(string rewardId)
    {
        var result = await _channelPoints.GetUnfulfilledNamesAsync(rewardId);

        return new JsonResult(new { names = result.Names, error = result.Error });
    }
}
