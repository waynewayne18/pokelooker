namespace Tracker.Ingest;

public class IngestOptions
{
    public const string Section = "Ingest";

    /// <summary>Comma-separated Showdown format ids, e.g. "gen9ou,gen9uu".</summary>
    public string Formats { get; set; } = "gen9ou";
    /// <summary>Smogon stats rating cutoff to import (0, 1500, 1695 or 1825 for OU; 0, 1500, 1630, 1760 for most others).</summary>
    public int RatingCutoff { get; set; } = 1825;
    /// <summary>How many months of stats to keep imported (for month-on-month trends).</summary>
    public int StatsMonths { get; set; } = 3;
    public int MinReplayRating { get; set; } = 1500;
    /// <summary>Upper bound on search pages (50 replays each) fetched per format per run.</summary>
    public int MaxReplayPagesPerRun { get; set; } = 10;
    /// <summary>Don't page back further than this.</summary>
    public int MaxReplayAgeDays { get; set; } = 14;
    /// <summary>Minimum gap between two requests to the same host.</summary>
    public int RequestDelayMs { get; set; } = 1000;
    /// <summary>On-disk cache for stats files and replay logs (both are immutable once published).</summary>
    public string CacheDirectory { get; set; } = ".cache";
    public string StatsBaseUrl { get; set; } = "https://www.smogon.com/stats/";
    public string ReplayBaseUrl { get; set; } = "https://replay.pokemonshowdown.com/";
    public string UserAgent { get; set; } = "ShowdownMetaTracker/0.1 (personal, non-commercial project)";

    public IReadOnlyList<string> FormatList =>
        Formats.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(Core.ShowdownId.From).Where(f => f.Length > 0).Distinct().ToList();
}
