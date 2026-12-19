using System.Text.Json;

namespace Tracker.Core.Replays;

public sealed record ReplaySearchEntry(string Id, string Format, DateTimeOffset UploadTime, int? Rating, IReadOnlyList<string> Players, bool Private);

public sealed record ReplaySearchPage(IReadOnlyList<ReplaySearchEntry> Entries, bool HasMore)
{
    /// <summary>The value to send as ?before= to get the next (older) page.</summary>
    public long? NextBefore => HasMore && Entries.Count > 0 ? Entries[^1].UploadTime.ToUnixTimeSeconds() : null;
}

/// <summary>Parses https://replay.pokemonshowdown.com/search.json?format=...&amp;before=...</summary>
public static class ReplaySearch
{
    /// <summary>The server returns up to 51 results; a 51st result only signals that another page exists.</summary>
    public const int PageSize = 50;

    public static ReplaySearchPage Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        var entries = new List<ReplaySearchEntry>();
        foreach (var e in doc.RootElement.EnumerateArray())
        {
            var players = e.TryGetProperty("players", out var p) && p.ValueKind == JsonValueKind.Array
                ? p.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            entries.Add(new ReplaySearchEntry(
                e.GetProperty("id").GetString() ?? "",
                e.TryGetProperty("format", out var f) ? f.GetString() ?? "" : "",
                DateTimeOffset.FromUnixTimeSeconds(e.GetProperty("uploadtime").GetInt64()),
                e.TryGetProperty("rating", out var r) && r.ValueKind == JsonValueKind.Number ? r.GetInt32() : null,
                players,
                e.TryGetProperty("private", out var pv) && pv.ValueKind == JsonValueKind.Number && pv.GetInt32() != 0));
        }
        var hasMore = entries.Count > PageSize;
        return new ReplaySearchPage(hasMore ? entries.Take(PageSize).ToList() : entries, hasMore);
    }
}
