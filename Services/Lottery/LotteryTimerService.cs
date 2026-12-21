namespace BingoOverlay.Services;

public class LotteryTimerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly LotteryRuntime _runtime;
    private readonly TimeProvider _time;

    public LotteryTimerService(
        IServiceScopeFactory scopeFactory,
        LotteryRuntime runtime,
        TimeProvider time)
    {
        _scopeFactory = scopeFactory;
        _runtime = runtime;
        _time = time;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var wake = new SemaphoreSlim(0);

        void OnChanged() => wake.Release();

        _runtime.Changed += OnChanged;

        try
        {
            await RunSafeAsync(service => service.RestoreAsync());

            while (!stoppingToken.IsCancellationRequested)
            {
                var endsAt = _runtime.Active?.EndsAt;

                if (endsAt == null)
                {
                    await wake.WaitAsync(stoppingToken);

                    continue;
                }

                var delay = endsAt.Value - _time.GetUtcNow();

                if (delay > TimeSpan.Zero)
                {
                    await wake.WaitAsync(delay, stoppingToken);

                    continue;
                }

                var drawn = await RunSafeAsync(service => service.DrawAsync());

                if (drawn == null)
                {
                    _runtime.SetActive(null);

                    await Task.Delay(TimeSpan.FromSeconds(1), stoppingToken);
                }
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
        finally
        {
            _runtime.Changed -= OnChanged;
        }
    }

    private async Task<T?> RunSafeAsync<T>(Func<LotteryService, Task<T>> action)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();

            return await action(scope.ServiceProvider.GetRequiredService<LotteryService>());
        }
        catch (Exception ex)
        {
            Console.WriteLine($"LotteryTimer error: {ex.Message}");

            return default;
        }
    }

    private Task RunSafeAsync(Func<LotteryService, Task> action) =>
        RunSafeAsync<object?>(async service =>
        {
            await action(service);

            return null;
        });
}
