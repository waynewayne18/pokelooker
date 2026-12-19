using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tracker.Core;
using Tracker.Core.Analytics;
using Tracker.Core.Replays;
using Tracker.Data;
using Tracker.Data.Entities;

namespace Tracker.Ingest.Services;

public sealed record ReplayRunSummary(string Format, int PagesRead, int Seen, int Imported, int SkippedLowRating, int SkippedIncomplete);

public class ReplayImporter(TrackerDbContext db, IReplaySource source, IOptions<IngestOptions> options, ILogger<ReplayImporter> logger)
{
    public async Task<IReadOnlyList<ReplayRunSummary>> RunScheduledAsync(CancellationToken ct)
    {
        var results = new List<ReplayRunSummary>();
        foreach (var format in options.Value.FormatList)
            results.Add(await ImportRecentAsync(format, ct));
        return results;
    }

    /// <summary>
    /// Pages back through recent replays (newest first) and imports rated ones above the minimum rating.
    /// Stops at the page limit, the age limit, or once a whole page was already imported on a previous run.
    /// </summary>
    public async Task<ReplayRunSummary> ImportRecentAsync(string format, CancellationToken ct, int? maxPages = null, int? minRating = null)
    {
        var o = options.Value;
        format = ShowdownId.From(format);
        var pagesLimit = maxPages ?? o.MaxReplayPagesPerRun;
        var ratingFloor = minRating ?? o.MinReplayRating;
        var oldest = DateTimeOffset.UtcNow.AddDays(-o.MaxReplayAgeDays);

        int pages = 0, seen = 0, imported = 0, lowRating = 0, incomplete = 0;
        long? before = null;

        while (pages < pagesLimit)
        {
            var page = await source.SearchAsync(format, before, ct);
            pages++;
            if (page.Entries.Count == 0) break;

            var ids = page.Entries.Select(e => e.Id).ToList();
            var known = (await db.Replays.Where(r => ids.Contains(r.Id)).Select(r => r.Id).ToListAsync(ct)).ToHashSet();
            var newOnPage = 0;

            foreach (var entry in page.Entries)
            {
                seen++;
                if (known.Contains(entry.Id)) continue;
                newOnPage++;
                if (entry.Private) continue;
                if (entry.UploadTime < oldest) continue;
                if ((entry.Rating ?? 0) < ratingFloor) { lowRating++; continue; }

                var json = await source.GetReplayAsync(entry.Id, ct);
                if (json is null) continue;

                ParsedReplay parsed;
                try { parsed = ReplayParser.Parse(json); }
                catch (Exception ex) { logger.LogWarning(ex, "Could not parse replay {Id}", entry.Id); continue; }

                if (!parsed.HasFullTeams) { incomplete++; continue; }
                db.Replays.Add(ToEntity(parsed, entry.Rating));
                imported++;
            }

            await db.SaveChangesAsync(ct);

            var reachedAgeLimit = page.Entries[^1].UploadTime < oldest;
            if (newOnPage == 0 || reachedAgeLimit || page.NextBefore is null) break;
            before = page.NextBefore;
        }

        var summary = new ReplayRunSummary(format, pages, seen, imported, lowRating, incomplete);
        logger.LogInformation("Replay ingest {Summary}", summary);
        return summary;
    }

    public static Replay ToEntity(ParsedReplay p, int? searchRating = null)
    {
        var playedAt = p.UploadTime.UtcDateTime;
        var replay = new Replay
        {
            Id = p.Id,
            Format = p.Format,
            UploadTime = playedAt,
            Rating = p.Rating ?? searchRating,
            Winner = p.Winner,
            ImportedAt = DateTime.UtcNow,
        };
        foreach (var side in new[] { p.P1, p.P2 })
        {
            replay.Teams.Add(new ReplayTeam
            {
                ReplayId = p.Id,
                Format = p.Format,
                PlayedAt = playedAt,
                Side = side.Slot,
                Player = side.Player,
                Rating = side.Rating,
                Won = p.Winner is null ? null : p.Winner == side.Slot,
                TeamKey = TeamAnalytics.TeamKey(side.Team),
                Species = side.Team.ToList(),
            });
        }
        return replay;
    }
}
