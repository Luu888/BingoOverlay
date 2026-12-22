using BingoOverlay.Data;
using BingoOverlay.Models;
using BingoOverlay.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace BingoOverlay.Services;

public class LotteryService
{
    private const int FinishedVisibleSeconds = 30;
    private const int PublishDelayMs = 500;

    private readonly BingoDbContext _db;
    private readonly LotteryRuntime _runtime;
    private readonly ILotteryBroadcaster _broadcaster;
    private readonly IChatSender _chat;
    private readonly TimeProvider _time;

    public LotteryService(
        BingoDbContext db,
        LotteryRuntime runtime,
        ILotteryBroadcaster broadcaster,
        IChatSender chat,
        TimeProvider time)
    {
        _db = db;
        _runtime = runtime;
        _broadcaster = broadcaster;
        _chat = chat;
        _time = time;
    }

    public Task<List<Lottery>> GetAllAsync() =>
        _db.Lotteries
            .OrderByDescending(x => x.IsDefault)
            .ThenBy(x => x.Name)
            .ToListAsync();

    public async Task<string?> SaveAsync(Lottery input)
    {
        input.Name = input.Name?.Trim() ?? string.Empty;
        input.Command = input.Command?.Trim() ?? string.Empty;

        var all = await _db.Lotteries.AsNoTracking().ToListAsync();
        var error = LotteryValidator.Validate(input, all);

        if (error != null)
            return error;

        Lottery entity;

        if (input.Id == 0)
        {
            entity = new Lottery();
            _db.Lotteries.Add(entity);
        }
        else
        {
            var existing = await _db.Lotteries.FindAsync(input.Id);

            if (existing == null)
                return "Nie znaleziono losowania.";

            entity = existing;
        }

        entity.Name = input.Name;
        entity.Command = input.Command;
        entity.SubscriberMultiplier = input.SubscriberMultiplier;
        entity.WinnerCount = input.WinnerCount;
        entity.TimerSeconds = input.TimerSeconds;

        var othersHaveDefault = all.Any(x => x.IsDefault && x.Id != entity.Id);

        entity.IsDefault = input.IsDefault || entity.IsDefault || !othersHaveDefault;

        if (entity.IsDefault)
        {
            foreach (var other in await _db.Lotteries.Where(x => x.IsDefault && x.Id != entity.Id).ToListAsync())
                other.IsDefault = false;
        }

        await _db.SaveChangesAsync();

        return null;
    }

    public async Task<string?> DeleteAsync(int id)
    {
        var lottery = await _db.Lotteries.FindAsync(id);

        if (lottery == null)
            return null;

        if (lottery.IsDefault)
            return "Nie można usunąć domyślnego losowania. Ustaw najpierw inne jako domyślne.";

        if (await _db.LotteryRuns.AnyAsync(x => x.Status == LotteryStatus.Open && x.LotteryId == id))
            return "Nie można usunąć trwającego losowania.";

        _db.Lotteries.Remove(lottery);
        await _db.SaveChangesAsync();

        return null;
    }

    public async Task SetDefaultAsync(int id)
    {
        var all = await _db.Lotteries.ToListAsync();

        if (all.All(x => x.Id != id))
            return;

        foreach (var lottery in all)
            lottery.IsDefault = lottery.Id == id;

        await _db.SaveChangesAsync();
    }

    public async Task<string?> StartAsync(int lotteryId)
    {
        var lottery = await _db.Lotteries.AsNoTracking().FirstOrDefaultAsync(x => x.Id == lotteryId);

        if (lottery == null)
            return "Nie znaleziono losowania.";

        if (await _db.LotteryRuns.AnyAsync(x => x.Status == LotteryStatus.Open))
            return "Inne losowanie już trwa.";

        var now = _time.GetUtcNow();

        var run = new LotteryRun
        {
            LotteryId = lottery.Id,
            Name = lottery.Name,
            Command = lottery.Command,
            SubscriberMultiplier = lottery.SubscriberMultiplier,
            WinnerCount = lottery.WinnerCount,
            TimerSeconds = lottery.TimerSeconds,
            StartedAt = now,
            EndsAt = lottery.TimerSeconds > 0 ? now.AddSeconds(lottery.TimerSeconds) : null,
            Status = LotteryStatus.Open
        };

        _db.LotteryRuns.Add(run);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return "Inne losowanie już trwa.";
        }

        _runtime.SetActive(new ActiveLottery(run.Id, run.Name, run.Command, run.EndsAt));

        await PublishSafeAsync(await GetStateAsync());

        await SendChatSafeAsync(
            [LotteryMessages.Start(run.Name, run.Command, run.SubscriberMultiplier, run.TimerSeconds)]);

        return null;
    }

    public async Task<string?> StartByNameAsync(string? name)
    {
        var all = await _db.Lotteries.AsNoTracking().ToListAsync();

        Lottery? lottery;

        if (string.IsNullOrWhiteSpace(name))
        {
            lottery = all.FirstOrDefault(x => x.IsDefault);

            if (lottery == null)
                return "Brak domyślnego losowania.";
        }
        else
        {
            lottery = all.FirstOrDefault(x => x.Name.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase));

            if (lottery == null)
                return $"Nie znaleziono losowania o nazwie „{name.Trim()}”.";
        }

        return await StartAsync(lottery.Id);
    }

    public async Task<bool> EnterAsync(string userId, string userName, bool isSubscriber)
    {
        var active = _runtime.Active;

        if (active == null || active.EntriesClosed || string.IsNullOrEmpty(userId))
            return false;

        var run = await _db.LotteryRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == active.RunId && x.Status == LotteryStatus.Open);

        if (run == null || run.EntriesClosed)
            return false;

        if (await _db.LotteryEntries.AnyAsync(x => x.RunId == run.Id && x.UserId == userId))
            return false;

        var entry = new LotteryEntry
        {
            RunId = run.Id,
            UserId = userId,
            UserName = userName,
            IsSubscriber = isSubscriber,
            Weight = isSubscriber ? run.SubscriberMultiplier : 1
        };

        _db.LotteryEntries.Add(entry);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            return false;
        }

        var total = _runtime.IncrementEntries();

        await PublishEntrySafeAsync(new LotteryEntryView(userName, entry.Weight, isSubscriber), total);
        await PublishEntriesAsync();

        return true;
    }

    public async Task<List<LotteryEntryView>> GetEntriesAsync()
    {
        var active = _runtime.Active;

        if (active == null)
            return [];

        return await _db.LotteryEntries
            .AsNoTracking()
            .Where(x => x.RunId == active.RunId)
            .OrderBy(x => x.Id)
            .Select(x => new LotteryEntryView(x.UserName, x.Weight, x.IsSubscriber))
            .ToListAsync();
    }

    public async Task<string?> RedrawAsync(int runId)
    {
        IReadOnlyList<string> messages;

        await _runtime.DrawGate.WaitAsync();

        try
        {
            if (await _db.LotteryRuns.AnyAsync(x => x.Status == LotteryStatus.Open))
                return "Najpierw zakończ trwające losowanie.";

            var run = await _db.LotteryRuns
                .Include(x => x.Winners)
                .FirstOrDefaultAsync(x => x.Id == runId && x.Status == LotteryStatus.Finished);

            if (run == null)
                return "Nie znaleziono zakończonego losowania.";

            var entries = await _db.LotteryEntries
                .Where(x => x.RunId == run.Id)
                .OrderBy(x => x.Id)
                .ToListAsync();

            if (entries.Count == 0)
                return "To losowanie nie miało zapisanych osób.";

            var winners = LotteryDrawer.Draw(entries, run.WinnerCount, Random.Shared);

            run.DrawCount++;
            run.FinishedAt = _time.GetUtcNow();

            foreach (var winner in winners)
            {
                run.Winners.Add(new LotteryWinner
                {
                    UserId = winner.Entry.UserId,
                    UserName = winner.Entry.UserName,
                    Weight = winner.Entry.Weight,
                    ChancePercent = winner.ChancePercent,
                    Position = winner.Position,
                    Round = run.DrawCount
                });
            }

            await _db.SaveChangesAsync();

            _runtime.SetLastResultRunId(run.Id);

            messages = LotteryMessages.Winners(
                winners.Select(x => (x.Entry.UserName, x.ChancePercent)).ToList(),
                redraw: true);
        }
        finally
        {
            _runtime.DrawGate.Release();
        }

        await PublishSafeAsync(await GetStateAsync());
        await SendChatSafeAsync(messages);

        return null;
    }

    public async Task<LotteryRun?> DrawAsync()
    {
        LotteryRun? run;
        IReadOnlyList<string> messages;

        await _runtime.DrawGate.WaitAsync();

        try
        {
            run = await _db.LotteryRuns
                .Include(x => x.Winners)
                .FirstOrDefaultAsync(x => x.Status == LotteryStatus.Open);

            if (run == null)
                return null;

            var entries = await _db.LotteryEntries
                .Where(x => x.RunId == run.Id)
                .OrderBy(x => x.Id)
                .ToListAsync();

            var winners = LotteryDrawer.Draw(entries, run.WinnerCount, Random.Shared);

            run.Status = LotteryStatus.Finished;
            run.FinishedAt = _time.GetUtcNow();
            run.TotalEntries = entries.Count;
            run.TotalWeight = entries.Sum(x => (double)x.Weight);

            foreach (var winner in winners)
            {
                run.Winners.Add(new LotteryWinner
                {
                    UserId = winner.Entry.UserId,
                    UserName = winner.Entry.UserName,
                    Weight = winner.Entry.Weight,
                    ChancePercent = winner.ChancePercent,
                    Position = winner.Position
                });
            }

            await _db.SaveChangesAsync();

            _runtime.SetActive(null);
            _runtime.SetLastResultRunId(run.Id);

            messages = LotteryMessages.Winners(
                winners.Select(x => (x.Entry.UserName, x.ChancePercent)).ToList());
        }
        finally
        {
            _runtime.DrawGate.Release();
        }

        await PublishSafeAsync(await GetStateAsync());
        await SendChatSafeAsync(messages);

        return run;
    }

    public async Task<string?> CloseEntriesAsync()
    {
        string name;
        int count;

        await _runtime.DrawGate.WaitAsync();

        try
        {
            var run = await _db.LotteryRuns.FirstOrDefaultAsync(x => x.Status == LotteryStatus.Open);

            if (run == null)
                return "Żadne losowanie nie trwa.";

            if (run.EntriesClosed)
                return "Zapisy są już zamknięte.";

            run.EntriesClosed = true;

            await _db.SaveChangesAsync();

            count = await _db.LotteryEntries.CountAsync(x => x.RunId == run.Id);
            name = run.Name;

            _runtime.SetActive(new ActiveLottery(run.Id, run.Name, run.Command, null, true), count);
        }
        finally
        {
            _runtime.DrawGate.Release();
        }

        await PublishSafeAsync(await GetStateAsync());
        await SendChatSafeAsync([LotteryMessages.EntriesClosed(name, count)]);

        return null;
    }

    public async Task<bool> CancelAsync()
    {
        await _runtime.DrawGate.WaitAsync();

        try
        {
            var run = await _db.LotteryRuns.FirstOrDefaultAsync(x => x.Status == LotteryStatus.Open);

            if (run == null)
                return false;

            run.Status = LotteryStatus.Cancelled;
            run.FinishedAt = _time.GetUtcNow();

            await _db.SaveChangesAsync();

            _runtime.SetActive(null);
        }
        finally
        {
            _runtime.DrawGate.Release();
        }

        await PublishSafeAsync(await GetStateAsync());

        return true;
    }

    public async Task<LotteryState> GetStateAsync()
    {
        var open = await _db.LotteryRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Status == LotteryStatus.Open);

        if (open != null)
        {
            var entries = await _db.LotteryEntries.CountAsync(x => x.RunId == open.Id);

            return new LotteryState(
                "open",
                open.Name,
                open.Command,
                open.EntriesClosed ? null : open.EndsAt,
                entries,
                [],
                null,
                open.EntriesClosed);
        }

        var lastResultId = _runtime.LastResultRunId;

        var query = _db.LotteryRuns
            .AsNoTracking()
            .Include(x => x.Winners)
            .Where(x => x.Status == LotteryStatus.Finished);

        var finished = lastResultId != null
            ? await query.FirstOrDefaultAsync(x => x.Id == lastResultId)
            : await query.OrderByDescending(x => x.Id).FirstOrDefaultAsync();

        if (finished?.FinishedAt == null
            || _time.GetUtcNow() - finished.FinishedAt.Value > TimeSpan.FromSeconds(FinishedVisibleSeconds))
            return LotteryState.Idle;

        return new LotteryState(
            "finished",
            finished.Name,
            finished.Command,
            null,
            finished.TotalEntries,
            finished.Winners
                .Where(x => x.Round == finished.DrawCount)
                .OrderBy(x => x.Position)
                .Select(x => new LotteryWinnerView(x.UserName, x.ChancePercent))
                .ToList(),
            finished.FinishedAt);
    }

    public Task<List<LotteryRun>> GetHistoryAsync(int take = 50) =>
        _db.LotteryRuns
            .AsNoTracking()
            .Include(x => x.Winners)
            .Where(x => x.Status != LotteryStatus.Open)
            .OrderByDescending(x => x.Id)
            .Take(take)
            .ToListAsync();

    public async Task RestoreAsync()
    {
        var run = await _db.LotteryRuns
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Status == LotteryStatus.Open);

        if (run == null)
        {
            _runtime.SetActive(null);
            return;
        }

        var entries = await _db.LotteryEntries.CountAsync(x => x.RunId == run.Id);

        _runtime.SetActive(
            new ActiveLottery(run.Id, run.Name, run.Command, run.EntriesClosed ? null : run.EndsAt, run.EntriesClosed),
            entries);
    }

    private async Task PublishEntriesAsync()
    {
        if (_runtime.TryClaimImmediatePublish())
        {
            var state = _runtime.OpenState();

            if (state != null)
                await PublishSafeAsync(state);

            return;
        }

        if (!_runtime.TryMarkPending())
            return;

        var runtime = _runtime;
        var broadcaster = _broadcaster;

        _ = Task.Run(async () =>
        {
            await Task.Delay(PublishDelayMs);

            runtime.ClearPending();

            var state = runtime.OpenState();

            if (state == null)
                return;

            try
            {
                await broadcaster.PublishAsync(state);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lottery publish error: {ex.Message}");
            }
        });
    }

    private async Task PublishEntrySafeAsync(LotteryEntryView entry, int total)
    {
        try
        {
            await _broadcaster.PublishEntryAsync(entry, total);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lottery publish error: {ex.Message}");
        }
    }

    private async Task PublishSafeAsync(LotteryState state)
    {
        try
        {
            await _broadcaster.PublishAsync(state);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Lottery publish error: {ex.Message}");
        }
    }

    private async Task SendChatSafeAsync(IReadOnlyList<string> messages)
    {
        foreach (var message in messages)
        {
            try
            {
                await _chat.SendAsync(message);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Lottery chat error: {ex.Message}");
            }
        }
    }
}
