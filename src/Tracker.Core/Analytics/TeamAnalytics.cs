namespace Tracker.Core.Analytics;

/// <summary>One team from one replay, and whether it won (null = tie/unknown).</summary>
public sealed record TeamGame(IReadOnlyList<string> Species, bool? Won, DateTimeOffset PlayedAt);

public sealed record GroupStats(IReadOnlyList<string> Pokemon, int Games, int Wins, int Losses, double WinRate, double Usage);

public static class TeamAnalytics
{
    public static string TeamKey(IEnumerable<string> species) =>
        string.Join('|', species.Select(ShowdownId.From).Order(StringComparer.Ordinal));

    /// <summary>Most common exact six-Pokémon teams.</summary>
    public static IReadOnlyList<GroupStats> Teams(IReadOnlyCollection<TeamGame> games, int minGames = 1, int limit = 50) =>
        Aggregate(games, g => g.Species.Count == 6 ? new[] { Sorted(g.Species) } : Array.Empty<string[]>(), minGames, limit);

    /// <summary>Most common pairs (size 2) or trios (size 3) appearing together on a team.</summary>
    public static IReadOnlyList<GroupStats> Cores(IReadOnlyCollection<TeamGame> games, int size, int minGames = 1, int limit = 50)
    {
        if (size is < 1 or > 6) throw new ArgumentOutOfRangeException(nameof(size));
        return Aggregate(games, g => Combinations(Sorted(g.Species), size), minGames, limit);
    }

    /// <summary>Per-Pokémon usage (share of teams) and win rate.</summary>
    public static IReadOnlyList<GroupStats> Pokemon(IReadOnlyCollection<TeamGame> games, int minGames = 1, int limit = 200) =>
        Cores(games, 1, minGames, limit);

    private static IReadOnlyList<GroupStats> Aggregate(
        IReadOnlyCollection<TeamGame> games, Func<TeamGame, IEnumerable<string[]>> groupsOf, int minGames, int limit)
    {
        var counts = new Dictionary<string, (string[] Members, int Games, int Wins, int Losses)>();
        foreach (var game in games)
        {
            foreach (var group in groupsOf(game))
            {
                var key = string.Join('|', group);
                counts.TryGetValue(key, out var c);
                c.Members ??= group;
                c.Games++;
                if (game.Won == true) c.Wins++;
                else if (game.Won == false) c.Losses++;
                counts[key] = c;
            }
        }

        var total = Math.Max(games.Count, 1);
        return counts.Values
            .Where(c => c.Games >= minGames)
            .Select(c => new GroupStats(
                c.Members, c.Games, c.Wins, c.Losses,
                c.Wins + c.Losses == 0 ? 0 : Math.Round((double)c.Wins / (c.Wins + c.Losses), 4),
                Math.Round((double)c.Games / total, 4)))
            .OrderByDescending(s => s.Games)
            .ThenByDescending(s => s.WinRate)
            .ThenBy(s => string.Join('|', s.Pokemon), StringComparer.Ordinal)
            .Take(limit)
            .ToList();
    }

    private static string[] Sorted(IEnumerable<string> species) =>
        species.Distinct().Order(StringComparer.Ordinal).ToArray();

    internal static IEnumerable<string[]> Combinations(string[] items, int k)
    {
        if (k > items.Length) yield break;
        var idx = Enumerable.Range(0, k).ToArray();
        while (true)
        {
            yield return idx.Select(i => items[i]).ToArray();
            var pos = k - 1;
            while (pos >= 0 && idx[pos] == items.Length - k + pos) pos--;
            if (pos < 0) yield break;
            idx[pos]++;
            for (var j = pos + 1; j < k; j++) idx[j] = idx[j - 1] + 1;
        }
    }
}
