using BingoOverlay.Models;

namespace BingoOverlay.Services;

public record DrawnWinner(LotteryEntry Entry, double ChancePercent, int Position);

public static class LotteryDrawer
{
    public static IReadOnlyList<DrawnWinner> Draw(
        IReadOnlyList<LotteryEntry> entries,
        int winnerCount,
        Random random)
    {
        if (entries.Count == 0 || winnerCount < 1)
            return [];

        var totalWeight = entries.Sum(x => (double)x.Weight);
        var pool = entries.ToList();
        var count = Math.Min(winnerCount, pool.Count);
        var winners = new List<DrawnWinner>(count);

        for (var position = 1; position <= count; position++)
        {
            var remaining = pool.Sum(x => (double)x.Weight);
            var roll = random.NextDouble() * remaining;
            var picked = pool[^1];
            var cumulative = 0.0;

            foreach (var candidate in pool)
            {
                cumulative += candidate.Weight;

                if (roll < cumulative)
                {
                    picked = candidate;
                    break;
                }
            }

            pool.Remove(picked);

            winners.Add(new DrawnWinner(
                picked,
                Math.Round(picked.Weight / totalWeight * 100, 1),
                position));
        }

        return winners;
    }
}
