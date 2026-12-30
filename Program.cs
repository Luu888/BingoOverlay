using BingoOverlay.Data;
using BingoOverlay.Hubs;
using BingoOverlay.Models;
using BingoOverlay.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Windows.Forms;


const string BingoConnectionString = "Data Source=bingo.db";

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.UseUrls("http://localhost:8888");

builder.Services.AddRazorPages();

builder
    .Services
    .AddControllersWithViews()
    .AddRazorOptions(options =>
    {
        options.ViewLocationFormats.Add("/Pages/Shared/{0}.cshtml");
    });

builder.Services.AddHttpClient();

builder.Services.AddDbContext<BingoDbContext>(
    options =>
    {
        options.UseSqlite(BingoConnectionString);
    });


builder.Services.AddSignalR();

builder.Services.AddScoped<BingoService>();
builder.Services.AddScoped<CountdownService>();
builder.Services.AddScoped<MessageTriggerService>();
builder.Services.AddScoped<TwitchCredentialsService>();
builder.Services.AddScoped<LotteryService>();
builder.Services.AddScoped<LotteryAppearanceService>();
builder.Services.AddSingleton<LotteryRuntime>();
builder.Services.AddSingleton<TwitchAuthService>();
builder.Services.AddSingleton<ChannelPointsService>();
builder.Services.AddSingleton<IChatSender, TwitchChatSender>();
builder.Services.AddSingleton<ILotteryBroadcaster, HubLotteryBroadcaster>();
builder.Services.AddScoped<WheelService>();
builder.Services.AddScoped<WheelAppearanceService>();
builder.Services.AddSingleton<WheelRuntime>();
builder.Services.AddSingleton<IWheelBroadcaster, HubWheelBroadcaster>();
builder.Services.AddScoped<RaceService>();
builder.Services.AddSingleton<RaceRuntime>();
builder.Services.AddSingleton<TwitchAvatarService>();
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddHostedService<TwitchEventSubService>();
builder.Services.AddHostedService<LotteryTimerService>();
builder.Services.AddHostedService<RaceLoopService>();


var app = builder.Build();

AutoUpdater.CleanupOldFilesInBackground();
if (await AutoUpdater.CheckAndUpdateAsync(args, BingoConnectionString))
{
    await app.DisposeAsync();
    return;
}

app.UseStaticFiles();

app.MapRazorPages();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapHub<BingoHub>("/bingoHub");




using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider
        .GetRequiredService<BingoDbContext>();

    await db.Database.MigrateAsync();

    if (!await db.Tiles.AnyAsync())
    {
        for (int i = 0; i < 25; i++)
        {
            db.Tiles.Add(
                new BingoTile
                {
                    Position = i + 1,
                    Text = $"Pole {i + 1}"
                });
        }

        await db.SaveChangesAsync();
    }

    if (!await db.BingoAppearance.AnyAsync())
    {
        db.BingoAppearance.Add(
            new BingoAppearance
            {
                TileColor = "#ff8fd8",
                TileColorEnd = "#c99cff",
                CompletedColor = "#7dffb2",
                CompletedColorEnd = "#32d583",
                TextColor = "#ffffff",
                BorderRadius = 22,
                TileSize = 120
            });

        await db.SaveChangesAsync();
    }

    await scope.ServiceProvider
        .GetRequiredService<TwitchCredentialsService>()
        .ImportFromConfigurationAsync(app.Configuration);

    if (!await db.Lotteries.AnyAsync())
    {
        db.Lotteries.Add(
            new Lottery
            {
                Name = "Losowanie",
                Command = "!ticket",
                SubscriberMultiplier = 5,
                WinnerCount = 1,
                TimerSeconds = 0,
                IsDefault = true
            });

        await db.SaveChangesAsync();
    }

    await scope.ServiceProvider
        .GetRequiredService<WheelService>()
        .EnsureDefaultAsync();

    if (!await db.MessageTriggerSettings.AnyAsync())
    {
        db.MessageTriggerSettings.Add(new MessageTriggerSettings());

        await db.SaveChangesAsync();
    }

    if (!await db.Settings.AnyAsync())
    {
        db.Settings.Add(
            new Settings
            {
                AllowModerators = true,
                AllowVips = false,
                HideOverlayAfterTime = false,
                HideOverlaySeconds = 60,
                IsOverlayVisible = true,
                LastOverlayActivity = DateTime.UtcNow
            });

        await db.SaveChangesAsync();
    }
}

app.Lifetime.ApplicationStarted.Register(() =>
{
    Process.Start(new ProcessStartInfo
    {
        FileName = "http://localhost:8888",
        UseShellExecute = true
    });
});

await app.StartAsync();

Application.Run(new TrayApplicationContext(app));

