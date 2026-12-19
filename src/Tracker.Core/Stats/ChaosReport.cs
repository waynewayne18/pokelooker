namespace Tracker.Core.Stats;

public sealed record ChaosReport(string Format, int Cutoff, long Battles, IReadOnlyList<PokemonStats> Pokemon);

public sealed record PokemonStats(
    string Name,
    int Rank,
    double Usage,
    long RawCount,
    IReadOnlyList<NamedShare> Abilities,
    IReadOnlyList<NamedShare> Items,
    IReadOnlyList<NamedShare> Moves,
    IReadOnlyList<NamedShare> Spreads,
    IReadOnlyList<NamedShare> TeraTypes,
    IReadOnlyList<NamedShare> Teammates,
    IReadOnlyList<Counter> Counters);
