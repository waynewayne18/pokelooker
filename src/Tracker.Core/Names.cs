using System.Text.Json;

namespace Tracker.Core;

public enum NameKind { Species, Move, Item, Ability, Type, Nature }

/// <summary>
/// Maps Showdown ids (as used in Smogon chaos files) back to display names.
/// The table is generated from @pkmn/dex by tools/names and embedded in this assembly.
/// </summary>
public static class Names
{
    private static readonly Lazy<Dictionary<NameKind, Dictionary<string, string>>> Tables = new(Load);

    public static string Display(NameKind kind, string idOrName)
    {
        if (string.IsNullOrEmpty(idOrName)) return idOrName;
        var id = ShowdownId.From(idOrName);
        if (Tables.Value.TryGetValue(kind, out var table) && table.TryGetValue(id, out var name)) return name;
        // Unknown (new Pokémon/move not in the table yet): fall back to a readable version of the input.
        return idOrName.Length > 0 && char.IsLower(idOrName[0]) ? char.ToUpperInvariant(idOrName[0]) + idOrName[1..] : idOrName;
    }

    public static bool IsKnownSpecies(string name) =>
        Tables.Value[NameKind.Species].ContainsKey(ShowdownId.From(name));

    private static Dictionary<NameKind, Dictionary<string, string>> Load()
    {
        using var stream = typeof(Names).Assembly.GetManifestResourceStream("Tracker.Core.names.json")
            ?? throw new InvalidOperationException("names.json resource missing");
        var raw = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(stream)!;
        return new()
        {
            [NameKind.Species] = raw["species"],
            [NameKind.Move] = raw["moves"],
            [NameKind.Item] = raw["items"],
            [NameKind.Ability] = raw["abilities"],
            [NameKind.Type] = raw["types"],
            [NameKind.Nature] = raw["natures"],
        };
    }
}
