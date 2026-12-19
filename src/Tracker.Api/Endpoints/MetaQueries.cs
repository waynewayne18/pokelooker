using Microsoft.EntityFrameworkCore;
using Tracker.Core;
using Tracker.Core.Analytics;
using Tracker.Data;
using Tracker.Data.Entities;

namespace Tracker.Api.Endpoints;

/// <summary>Database reads shared by the endpoints.</summary>
public class MetaQueries(TrackerDbContext db, TimeProvider clock)
{
    /// <summary>Finds the stats file to use: the requested month/cutoff, or the latest month at the highest cutoff.</summary>
    public async Task<StatsMonth?> ResolveMonthAsync(string format, string? month, int? cutoff, CancellationToken ct)
    {
        var q = db.StatsMonths.AsNoTracking().Where(s => s.Format == format);
        if (cutoff is { } c) q = q.Where(s => s.Cutoff == c);
        if (!string.IsNullOrEmpty(month)) q = q.Where(s => s.Month == month);
        return await q.OrderByDescending(s => s.Month).ThenByDescending(s => s.Cutoff).FirstOrDefaultAsync(ct);
    }

    public async Task<StatsMonth?> PreviousMonthAsync(StatsMonth current, CancellationToken ct) =>
        await db.StatsMonths.AsNoTracking()
            .Where(s => s.Format == current.Format && s.Cutoff == current.Cutoff && string.Compare(s.Month, current.Month) < 0)
            .OrderByDescending(s => s.Month)
            .FirstOrDefaultAsync(ct);

    public Task<List<TeamGame>> RecentGamesAsync(string format, int days, CancellationToken ct) =>
        GamesSinceAsync(format, clock.GetUtcNow().UtcDateTime.AddDays(-days), ct);

    /// <summary>Midnight UTC on the Monday that starts the ISO week <paramref name="weeksBack"/> weeks before this one.</summary>
    public DateTime StartOfWeek(int weeksBack)
    {
        var today = clock.GetUtcNow().UtcDateTime.Date;
        var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
        return DateTime.SpecifyKind(monday.AddDays(-7 * weeksBack), DateTimeKind.Utc);
    }

    public async Task<List<TeamGame>> GamesSinceAsync(string format, DateTime since, CancellationToken ct)
    {
        var rows = await db.ReplayTeams.AsNoTracking()
            .Where(t => t.Format == format && t.PlayedAt >= since)
            .Select(t => new { t.Species, t.Won, t.PlayedAt })
            .ToListAsync(ct);
        return rows.Select(r => new TeamGame(r.Species, r.Won, new DateTimeOffset(DateTime.SpecifyKind(r.PlayedAt, DateTimeKind.Utc)))).ToList();
    }

    public DateTimeOffset Now => clock.GetUtcNow();

    public static string Normalize(string format) => ShowdownId.From(format);
}
