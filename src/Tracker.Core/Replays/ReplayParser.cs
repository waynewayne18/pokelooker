using System.Text.Json;

namespace Tracker.Core.Replays;

/// <summary>
/// Parses https://replay.pokemonshowdown.com/{id}.json. Teams come from team preview (|poke| lines),
/// the winner from the |win| line, and ratings from |player| lines.
/// </summary>
public static class ReplayParser
{
    public static ParsedReplay Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        var id = root.GetProperty("id").GetString() ?? "";
        var format = root.TryGetProperty("formatid", out var f) ? f.GetString() ?? "" : "";
        var upload = root.TryGetProperty("uploadtime", out var u) && u.ValueKind == JsonValueKind.Number
            ? DateTimeOffset.FromUnixTimeSeconds(u.GetInt64())
            : DateTimeOffset.MinValue;
        int? rating = root.TryGetProperty("rating", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetInt32() : null;
        var log = root.TryGetProperty("log", out var l) ? l.GetString() ?? "" : "";
        if (string.IsNullOrEmpty(format)) format = id.Split('-')[0];

        return ParseLog(id, format, upload, rating, log);
    }

    public static ParsedReplay ParseLog(string id, string format, DateTimeOffset uploadTime, int? rating, string log)
    {
        var names = new string[3];
        var ratings = new int?[3];
        var teams = new[] { new List<string>(), new List<string>(), new List<string>() };
        string? winnerName = null;
        string? formatFromLog = null;

        foreach (var rawLine in log.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.Length < 2 || line[0] != '|') continue;
            var parts = line.Split('|');
            if (parts.Length < 2) continue;

            switch (parts[1])
            {
                case "player" when parts.Length >= 4:
                    var slot = Slot(parts[2]);
                    if (slot == 0 || string.IsNullOrEmpty(parts[3])) break;
                    names[slot] = parts[3];
                    if (parts.Length >= 6 && int.TryParse(parts[5], out var pr)) ratings[slot] = pr;
                    break;
                case "poke" when parts.Length >= 4:
                    var side = Slot(parts[2]);
                    if (side != 0) teams[side].Add(NormalizeSpecies(parts[3]));
                    break;
                case "win" when parts.Length >= 3:
                    winnerName = parts[2];
                    break;
                case "tie":
                    winnerName = null;
                    break;
                case "tier" when parts.Length >= 3:
                    formatFromLog ??= parts[2];
                    break;
            }
        }

        int? winner = null;
        if (winnerName is not null)
        {
            if (winnerName == names[1]) winner = 1;
            else if (winnerName == names[2]) winner = 2;
            else if (ShowdownId.From(winnerName) == ShowdownId.From(names[1])) winner = 1;
            else if (ShowdownId.From(winnerName) == ShowdownId.From(names[2])) winner = 2;
        }

        return new ParsedReplay(
            id,
            ShowdownId.From(format),
            uploadTime,
            rating ?? MaxRating(ratings[1], ratings[2]),
            new ReplaySide(1, names[1] ?? "", ratings[1], teams[1]),
            new ReplaySide(2, names[2] ?? "", ratings[2], teams[2]),
            winner);
    }

    /// <summary>
    /// "Great Tusk, L100" -> "Great Tusk"; "Kingambit, F" -> "Kingambit"; "Urshifu-*" -> "Urshifu".
    /// Team preview hides some formes (Urshifu, Zacian, Silvally, ...) behind "-*".
    /// </summary>
    public static string NormalizeSpecies(string details)
    {
        var name = details.Split(',')[0].Trim();
        if (name.EndsWith("-*", StringComparison.Ordinal)) name = name[..^2];
        return Names.Display(NameKind.Species, name);
    }

    private static int Slot(string side) => side.StartsWith("p1", StringComparison.Ordinal) ? 1
        : side.StartsWith("p2", StringComparison.Ordinal) ? 2 : 0;

    private static int? MaxRating(int? a, int? b) => a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);
}
