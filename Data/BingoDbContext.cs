using Microsoft.EntityFrameworkCore;
using BingoOverlay.Models;

namespace BingoOverlay.Data;

public class BingoDbContext : DbContext
{
    public BingoDbContext(
        DbContextOptions<BingoDbContext> options)
        : base(options)
    {
    }

    public DbSet<BingoTile> Tiles => Set<BingoTile>();
    public DbSet<TwitchAuth> TwitchAuth { get; set; }
    public DbSet<BingoAppearance> BingoAppearance { get; set; }
    public DbSet<Settings> Settings { get; set; }
    public DbSet<CountdownSettings> CountdownSettings { get; set; }
    public DbSet<TwitchCredentials> TwitchCredentials { get; set; }
    public DbSet<MessageTrigger> MessageTriggers { get; set; }
    public DbSet<MessageTriggerSettings> MessageTriggerSettings { get; set; }
    public DbSet<Lottery> Lotteries => Set<Lottery>();
    public DbSet<LotteryRun> LotteryRuns => Set<LotteryRun>();
    public DbSet<LotteryEntry> LotteryEntries => Set<LotteryEntry>();
    public DbSet<LotteryWinner> LotteryWinners => Set<LotteryWinner>();
    public DbSet<LotteryAppearance> LotteryAppearance => Set<LotteryAppearance>();

    public DbSet<Wheel> Wheels => Set<Wheel>();
    public DbSet<WheelItem> WheelItems => Set<WheelItem>();
    public DbSet<WheelSpin> WheelSpins => Set<WheelSpin>();
    public DbSet<WheelSettings> WheelSettings => Set<WheelSettings>();
    public DbSet<WheelAppearance> WheelAppearance => Set<WheelAppearance>();

    public DbSet<Race> Races => Set<Race>();
    public DbSet<RaceParticipant> RaceParticipants => Set<RaceParticipant>();
    public DbSet<RaceSettings> RaceSettings => Set<RaceSettings>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Race>()
            .HasMany(x => x.Participants)
            .WithOne()
            .HasForeignKey(x => x.RaceId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Lottery>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<LotteryRun>()
            .HasIndex(x => x.Status)
            .IsUnique()
            .HasFilter("\"Status\" = 0");

        modelBuilder.Entity<LotteryRun>()
            .HasMany(x => x.Winners)
            .WithOne(x => x.Run)
            .HasForeignKey(x => x.RunId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LotteryEntry>()
            .HasOne(x => x.Run)
            .WithMany()
            .HasForeignKey(x => x.RunId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<LotteryEntry>()
            .HasIndex(x => new { x.RunId, x.UserId })
            .IsUnique();

        modelBuilder.Entity<Wheel>()
            .HasIndex(x => x.Name)
            .IsUnique();

        modelBuilder.Entity<Wheel>()
            .HasMany(x => x.Items)
            .WithOne()
            .HasForeignKey(x => x.WheelId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
