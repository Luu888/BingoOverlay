namespace BingoOverlay.Services;

public static class RaceChatRouter
{
    public static async Task HandleAsync(
        string? message,
        RaceChatter chatter,
        RaceRuntime runtime,
        RaceService service,
        IChatSender chat,
        DateTime now)
    {
        var tokens = message?.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (tokens is not { Length: > 0 })
            return;

        if (tokens[0].Equals(RaceService.StartCommand, StringComparison.OrdinalIgnoreCase)
            || tokens[0].Equals("!wyścig", StringComparison.OrdinalIgnoreCase))
        {
            var stop = tokens.Length > 1 && tokens[1].Equals("stop", StringComparison.OrdinalIgnoreCase);
            var settings = await service.GetSettingsAsync();

            var allowed = chatter.IsBroadcaster || (!stop
                && ((chatter.IsModerator && settings.StartModerators)
                    || (chatter.IsVip && settings.StartVips)
                    || (chatter.IsSubscriber && settings.StartSubscribers)));

            if (!allowed)
                return;

            var error = stop
                ? await service.CancelAsync()
                : await service.StartAsync(enforceCooldown: !chatter.IsBroadcaster);

            if (error != null && (chatter.IsBroadcaster || runtime.TryClaimNotice(now)))
                await chat.SendAsync(error);

            return;
        }

        if (tokens.Length != 1 || runtime.ActiveCommands is not { } commands)
            return;

        if (tokens[0].Equals(commands.JoinCommand, StringComparison.OrdinalIgnoreCase))
            runtime.TryJoin(chatter.Id, chatter.Name);
        else if (tokens[0].Equals(commands.BoostCommand, StringComparison.OrdinalIgnoreCase))
            runtime.TryBoost(chatter.Id, now);
    }
}
