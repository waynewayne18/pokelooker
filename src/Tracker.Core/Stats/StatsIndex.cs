using System.Text.RegularExpressions;

namespace Tracker.Core.Stats;

/// <summary>Reads Smogon's plain HTML directory listings.</summary>
public static partial class StatsIndex
{
    [GeneratedRegex(@"href=""(\d{4}-\d{2})(-DLC\d+|-H\d+)?/""")]
    private static partial Regex MonthLink();

    /// <summary>Month folders (e.g. "2026-11") in ascending order. Variant folders like "2023-01-DLC1" are ignored.</summary>
    public static IReadOnlyList<string> ParseMonths(string html) =>
        MonthLink().Matches(html)
            .Where(m => !m.Groups[2].Success)
            .Select(m => m.Groups[1].Value)
            .Distinct()
            .Order(StringComparer.Ordinal)
            .ToList();

    public static string ChaosPath(string month, string format, int cutoff) => $"{month}/chaos/{format}-{cutoff}.json";
}
