namespace BingoOverlay.Services;

public static class LotteryChatRouter
{
    public static async Task HandleAsync(
        string? message,
        string chatterId,
        string chatterName,
        bool isBroadcaster,
        bool isSubscriber,
        LotteryRuntime runtime,
        LotteryService service,
        IChatSender chat)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        var text = message.Trim();
        var command = LotteryCommandParser.Parse(text);

        if (command.Kind != LotteryCommandKind.None)
        {
            if (!isBroadcaster)
                return;

            if (command.Kind == LotteryCommandKind.Start)
            {
                var error = await service.StartByNameAsync(command.Name);

                if (error != null)
                    await chat.SendAsync(error);

                return;
            }

            if (command.Kind == LotteryCommandKind.Close)
            {
                var error = await service.CloseEntriesAsync();

                if (error != null)
                    await chat.SendAsync(error);

                return;
            }

            if (await service.DrawAsync() == null)
                await chat.SendAsync("Żadne losowanie nie trwa.");

            return;
        }

        var active = runtime.Active;

        if (active == null)
            return;

        if (text.Equals(active.Command, StringComparison.OrdinalIgnoreCase))
            await service.EnterAsync(chatterId, chatterName, isSubscriber);
    }
}
