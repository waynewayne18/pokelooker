using System.Text;
using Tracker.Core.Stats;

namespace Tracker.Core.Export;

/// <summary>Builds a Showdown import/export paste using each Pokémon's most common set.</summary>
public static class ShowdownExport
{
    private static readonly string[] StatNames = ["HP", "Atk", "Def", "SpA", "SpD", "Spe"];

    public static string MostCommonSet(PokemonStats stats)
    {
        var sb = new StringBuilder();
        var item = stats.Items.FirstOrDefault()?.Name;
        sb.Append(stats.Name);
        if (!string.IsNullOrEmpty(item) && item != "Nothing") sb.Append(" @ ").Append(item);
        sb.AppendLine();
        if (stats.Abilities.FirstOrDefault() is { } ability) sb.Append("Ability: ").AppendLine(ability.Name);
        if (stats.TeraTypes.FirstOrDefault() is { } tera) sb.Append("Tera Type: ").AppendLine(tera.Name);

        if (stats.Spreads.FirstOrDefault() is { } spread && TryParseSpread(spread.Name, out var nature, out var evs))
        {
            var evText = string.Join(" / ", evs.Select((v, i) => (v, i)).Where(x => x.v > 0).Select(x => $"{x.v} {StatNames[x.i]}"));
            if (evText.Length > 0) sb.Append("EVs: ").AppendLine(evText);
            sb.Append(nature).AppendLine(" Nature");
        }

        foreach (var move in stats.Moves.Take(4)) sb.Append("- ").AppendLine(move.Name);
        return sb.ToString();
    }

    public static string Team(IEnumerable<PokemonStats> team) =>
        string.Join(Environment.NewLine, team.Select(MostCommonSet));

    /// <summary>Parses Smogon spread keys like "Jolly:0/252/4/0/0/252".</summary>
    public static bool TryParseSpread(string spread, out string nature, out int[] evs)
    {
        nature = "";
        evs = [];
        var parts = spread.Split(':');
        if (parts.Length != 2) return false;
        var numbers = parts[1].Split('/');
        if (numbers.Length != 6) return false;
        var values = new int[6];
        for (var i = 0; i < 6; i++)
            if (!int.TryParse(numbers[i], out values[i])) return false;
        nature = Names.Display(NameKind.Nature, parts[0]);
        evs = values;
        return true;
    }
}
