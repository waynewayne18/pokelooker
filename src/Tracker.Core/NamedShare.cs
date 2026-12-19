namespace Tracker.Core;

/// <summary>A name and the fraction (0..1) of a Pokémon's sets that use it.</summary>
public sealed record NamedShare(string Name, double Share);

/// <summary>A check/counter entry from Smogon's "Checks and Counters" block.</summary>
/// <param name="Score">Smogon's conservative score (mean minus 4 std devs) of how often this Pokémon KOs or forces out the target.</param>
/// <param name="Matchups">Number of encounters the score is based on.</param>
public sealed record Counter(string Name, double Score, double Matchups);
