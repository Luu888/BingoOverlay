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
}