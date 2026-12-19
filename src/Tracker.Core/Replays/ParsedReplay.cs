namespace Tracker.Core.Replays;

public sealed record ReplaySide(int Slot, string Player, int? Rating, IReadOnlyList<string> Team);

/// <param name="Winner">1 or 2, or null for a tie / unfinished battle.</param>
public sealed record ParsedReplay(
    string Id,
    string Format,
    DateTimeOffset UploadTime,
    int? Rating,
    ReplaySide P1,
    ReplaySide P2,
    int? Winner)
{
    public bool HasFullTeams => P1.Team.Count == 6 && P2.Team.Count == 6;
}
