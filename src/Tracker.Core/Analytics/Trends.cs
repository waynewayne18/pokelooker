namespace Tracker.Core.Analytics;

public sealed record UsagePoint(string Period, double Usage);

public sealed record TrendEntry(string Pokemon, double From, double To, double Change, IReadOnlyList<UsagePoint> Series);

public sealed record TrendReport(string FromPeriod, string ToPeriod, IReadOnlyList<TrendEntry> Risers, IReadOnlyList<TrendEntry> Fallers);

public static class Trends
{
    /// <summary>
    /// Compares usage between the first and last period. <paramref name="usage"/> maps period -> (Pokémon -> usage 0..1).
    /// A Pokémon missing from a period counts as 0 usage there.
    /// </summary>
    public static TrendReport Compare(IReadOnlyDictionary<string, IReadOnlyDictionary<string, double>> usage, int limit = 15, double minUsage = 0.01)
    {
        var periods = usage.Keys.Order(StringComparer.Ordinal).ToList();
        if (periods.Count < 2)
            return new TrendReport(periods.FirstOrDefault() ?? "", periods.LastOrDefault() ?? "", [], []);

        var first = periods[0];
        var last = periods[^1];
        var names = usage.Values.SelectMany(v => v.Keys).Distinct();

        var entries = names
            .Select(name =>
            {
                var series = periods.Select(p => new UsagePoint(p, usage[p].GetValueOrDefault(name))).ToList();
                var from = series[0].Usage;
                var to = series[^1].Usage;
                return new TrendEntry(name, from, to, Math.Round(to - from, 5), series);
            })
            .Where(e => Math.Max(e.From, e.To) >= minUsage)
            .ToList();

        return new TrendReport(
            first, last,
            entries.Where(e => e.Change > 0).OrderByDescending(e => e.Change).Take(limit).ToList(),
            entries.Where(e => e.Change < 0).OrderBy(e => e.Change).Take(limit).ToList());
    }

    /// <summary>ISO week label like "2026-W51".</summary>
    public static string WeekLabel(DateTimeOffset time)
    {
        var date = time.UtcDateTime;
        return $"{System.Globalization.ISOWeek.GetYear(date)}-W{System.Globalization.ISOWeek.GetWeekOfYear(date):00}";
    }
}
