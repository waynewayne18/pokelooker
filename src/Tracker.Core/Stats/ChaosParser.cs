using System.Text.Json;

namespace Tracker.Core.Stats;

/// <summary>
/// Parses Smogon "chaos" usage files (https://www.smogon.com/stats/YYYY-MM/chaos/{format}-{cutoff}.json).
/// Abilities/items/moves/spreads/tera/teammates are weighted counts; they're turned into shares by dividing
/// by the Pokémon's total weight (the sum of its ability weights, since every set has exactly one ability).
/// </summary>
public static class ChaosParser
{
    public const int DefaultTopEntries = 30;

    /// <summary>
    /// Raise this when a parser change should apply to months that are already imported:
    /// the scheduled stats job re-imports any month stored with a lower version.
    /// </summary>
    public const int Version = 1;

    public static ChaosReport Parse(Stream json, int maxEntries = DefaultTopEntries)
    {
        using var doc = JsonDocument.Parse(json);
        return Parse(doc.RootElement, maxEntries);
    }

    public static ChaosReport Parse(string json, int maxEntries = DefaultTopEntries)
    {
        using var doc = JsonDocument.Parse(json);
        return Parse(doc.RootElement, maxEntries);
    }

    private static ChaosReport Parse(JsonElement root, int maxEntries)
    {
        var info = root.GetProperty("info");
        var format = info.GetProperty("metagame").GetString() ?? "";
        var cutoff = (int)Math.Round(GetNumber(info, "cutoff"));
        var battles = (long)GetNumber(info, "number of battles");

        var list = new List<PokemonStats>();
        foreach (var mon in root.GetProperty("data").EnumerateObject())
        {
            var d = mon.Value;
            var abilities = Weights(d, "Abilities");
            var total = abilities.Sum(a => a.Value);
            if (total <= 0) total = Weights(d, "Items").Sum(a => a.Value);
            if (total <= 0) continue;

            list.Add(new PokemonStats(
                Name: Names.Display(NameKind.Species, mon.Name),
                Rank: 0,
                Usage: GetNumber(d, "usage"),
                RawCount: (long)GetNumber(d, "Raw count"),
                Abilities: ToShares(abilities, total, NameKind.Ability, maxEntries),
                Items: ToShares(Weights(d, "Items"), total, NameKind.Item, maxEntries),
                // Moves are listed per set (4 per set), so shares can sum to ~4; "" is an empty slot.
                Moves: ToShares(Weights(d, "Moves").Where(m => m.Key.Length > 0), total, NameKind.Move, maxEntries),
                Spreads: ToShares(Weights(d, "Spreads"), total, null, maxEntries),
                TeraTypes: ToShares(Weights(d, "Tera Types").Where(t => t.Key != "nothing"), total, NameKind.Type, maxEntries),
                Teammates: ToShares(Weights(d, "Teammates"), total, NameKind.Species, maxEntries),
                Counters: Counters(d, maxEntries)));
        }

        var ranked = list
            .OrderByDescending(p => p.Usage)
            .ThenBy(p => p.Name, StringComparer.Ordinal)
            .Select((p, i) => p with { Rank = i + 1 })
            .ToList();
        return new ChaosReport(format, cutoff, battles, ranked);
    }

    private static List<KeyValuePair<string, double>> Weights(JsonElement mon, string property)
    {
        var result = new List<KeyValuePair<string, double>>();
        if (!mon.TryGetProperty(property, out var obj) || obj.ValueKind != JsonValueKind.Object) return result;
        foreach (var p in obj.EnumerateObject())
            if (p.Value.ValueKind == JsonValueKind.Number) result.Add(new(p.Name, p.Value.GetDouble()));
        return result;
    }

    private static IReadOnlyList<NamedShare> ToShares(IEnumerable<KeyValuePair<string, double>> weights, double total, NameKind? kind, int max) =>
        weights
            .Where(w => w.Value > 0)
            .OrderByDescending(w => w.Value)
            .Take(max)
            .Select(w => new NamedShare(kind is { } k ? Names.Display(k, w.Key) : w.Key, Math.Round(w.Value / total, 5)))
            .ToList();

    private static IReadOnlyList<Counter> Counters(JsonElement mon, int max)
    {
        var result = new List<Counter>();
        if (!mon.TryGetProperty("Checks and Counters", out var obj) || obj.ValueKind != JsonValueKind.Object) return result;
        foreach (var p in obj.EnumerateObject())
        {
            // n = matchups, p = KO-or-switch probability, d = standard deviation.
            // Files hold either {"n":..,"p":..,"d":..} or the same three numbers as an array.
            double n, prob, sd;
            if (p.Value.ValueKind == JsonValueKind.Object)
            {
                (n, prob, sd) = (GetNumber(p.Value, "n"), GetNumber(p.Value, "p"), GetNumber(p.Value, "d"));
            }
            else if (p.Value.ValueKind == JsonValueKind.Array && p.Value.GetArrayLength() >= 3)
            {
                (n, prob, sd) = (p.Value[0].GetDouble(), p.Value[1].GetDouble(), p.Value[2].GetDouble());
            }
            else continue;

            result.Add(new Counter(Names.Display(NameKind.Species, p.Name), Math.Round(prob - 4 * sd, 5), n));
        }
        return result.OrderByDescending(c => c.Score).Take(max).ToList();
    }

    private static double GetNumber(JsonElement obj, string name) =>
        obj.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;
}
