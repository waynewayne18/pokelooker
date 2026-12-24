using Tracker.Core;

namespace Tracker.Data.Entities;

/// <summary>One imported Smogon chaos file: a format, month and rating cutoff.</summary>
public class StatsMonth
{
    public int Id { get; set; }
    public required string Format { get; set; }
    /// <summary>"YYYY-MM"</summary>
    public required string Month { get; set; }
    public int Cutoff { get; set; }
    public long Battles { get; set; }
    public DateTime ImportedAt { get; set; }
    /// <summary>ChaosParser.Version at import time; older months are re-imported.</summary>
    public int ParserVersion { get; set; }
    public List<PokemonUsage> Pokemon { get; set; } = [];
}

public class PokemonUsage
{
    public int Id { get; set; }
    public int StatsMonthId { get; set; }
    public StatsMonth? StatsMonth { get; set; }
    public required string Pokemon { get; set; }
    /// <summary>Showdown id ("greattusk"), used for lookups by name.</summary>
    public required string PokemonId { get; set; }
    public int Rank { get; set; }
    public double Usage { get; set; }
    public long RawCount { get; set; }
    public List<NamedShare> Abilities { get; set; } = [];
    public List<NamedShare> Items { get; set; } = [];
    public List<NamedShare> Moves { get; set; } = [];
    public List<NamedShare> Spreads { get; set; } = [];
    public List<NamedShare> TeraTypes { get; set; } = [];
    public List<NamedShare> Teammates { get; set; } = [];
    public List<Counter> Counters { get; set; } = [];
}

public class Replay
{
    /// <summary>Showdown replay id, e.g. "gen9ou-2263848203".</summary>
    public required string Id { get; set; }
    public required string Format { get; set; }
    public DateTime UploadTime { get; set; }
    public int? Rating { get; set; }
    /// <summary>1, 2 or null (tie).</summary>
    public int? Winner { get; set; }
    public DateTime ImportedAt { get; set; }
    public List<ReplayTeam> Teams { get; set; } = [];
}

public class ReplayTeam
{
    public long Id { get; set; }
    public required string ReplayId { get; set; }
    public Replay? Replay { get; set; }
    public required string Format { get; set; }
    public DateTime PlayedAt { get; set; }
    public int Side { get; set; }
    public required string Player { get; set; }
    public int? Rating { get; set; }
    public bool? Won { get; set; }
    /// <summary>Sorted species ids joined with '|', so identical teams group together.</summary>
    public required string TeamKey { get; set; }
    public List<string> Species { get; set; } = [];
}
