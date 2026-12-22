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

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
    }
}
