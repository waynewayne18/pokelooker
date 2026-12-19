using Microsoft.EntityFrameworkCore;
using Tracker.Core;
using Tracker.Core.Analytics;
using Tracker.Core.Export;
using Tracker.Core.Stats;
using Tracker.Data;
using Tracker.Data.Entities;

namespace Tracker.Api.Endpoints;

public static class FormatEndpoints
{
    public static void MapFormatEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/formats", ListFormats).WithName("ListFormats");

        var f = app.MapGroup("/formats/{format}");
        f.MapGet("/top", Top).WithName("TopPokemon");
        f.MapGet("/pokemon/{name}", Pokemon).WithName("PokemonDetail");
        f.MapGet("/trends", MonthlyTrends).WithName("MonthlyTrends");
        f.MapGet("/trends/weekly", WeeklyTrends).WithName("WeeklyTrends");
        f.MapGet("/teams", Teams).WithName("Teams");
        f.MapGet("/cores", Cores).WithName("Cores");
        f.MapGet("/replay-usage", ReplayUsage).WithName("ReplayUsage");
        f.MapGet("/export", Export).WithName("ExportTeam");
    }

    private static async Task<IResult> ListFormats(TrackerDbContext db, CancellationToken ct)
    {
        var stats = await db.StatsMonths.AsNoTracking().Select(s => new { s.Format, s.Month, s.Cutoff }).ToListAsync(ct);
        var replays = await db.Replays.AsNoTracking()
            .GroupBy(r => r.Format)
            .Select(g => new { Format = g.Key, Count = g.Count(), Latest = g.Max(r => r.UploadTime) })
            .ToListAsync(ct);

        var formats = stats.Select(s => s.Format).Union(replays.Select(r => r.Format)).Order().Select(format =>
        {
            var r = replays.FirstOrDefault(x => x.Format == format);
            return new
            {
                format,
                months = stats.Where(s => s.Format == format).Select(s => s.Month).Distinct().OrderDescending().ToList(),
                cutoffs = stats.Where(s => s.Format == format).Select(s => s.Cutoff).Distinct().Order().ToList(),
                replays = r?.Count ?? 0,
                latestReplay = r is null ? (DateTime?)null : DateTime.SpecifyKind(r.Latest, DateTimeKind.Utc),
            };
        });
        return Results.Ok(formats);
    }

    private static async Task<IResult> Top(string format, string? month, int? cutoff, int? limit, MetaQueries q, TrackerDbContext db, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var sm = await q.ResolveMonthAsync(format, month, cutoff, ct);
        if (sm is null) return NoStats(format, month);
        var take = Math.Clamp(limit ?? 50, 1, 500);

        var rows = await db.PokemonUsage.AsNoTracking()
            .Where(p => p.StatsMonthId == sm.Id)
            .OrderBy(p => p.Rank).Take(take)
            .Select(p => new { p.Rank, p.Pokemon, p.PokemonId, p.Usage, p.RawCount })
            .ToListAsync(ct);

        var prev = await q.PreviousMonthAsync(sm, ct);
        var prevUsage = prev is null ? new Dictionary<string, (double Usage, int Rank)>() :
            (await db.PokemonUsage.AsNoTracking().Where(p => p.StatsMonthId == prev.Id)
                .Select(p => new { p.PokemonId, p.Usage, p.Rank }).ToListAsync(ct))
            .ToDictionary(p => p.PokemonId, p => (p.Usage, p.Rank));

        return Results.Ok(new
        {
            format,
            month = sm.Month,
            cutoff = sm.Cutoff,
            battles = sm.Battles,
            previousMonth = prev?.Month,
            pokemon = rows.Select(r => new
            {
                r.Rank,
                pokemon = r.Pokemon,
                slug = ShowdownId.Slug(r.Pokemon),
                r.Usage,
                r.RawCount,
                usageChange = prev is null ? (double?)null : Math.Round(r.Usage - (prevUsage.TryGetValue(r.PokemonId, out var p) ? p.Usage : 0), 5),
                previousRank = prevUsage.TryGetValue(r.PokemonId, out var pr) ? pr.Rank : (int?)null,
            }),
        });
    }

    private static async Task<IResult> Pokemon(string format, string name, string? month, int? cutoff, int? days,
        MetaQueries q, TrackerDbContext db, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var sm = await q.ResolveMonthAsync(format, month, cutoff, ct);
        if (sm is null) return NoStats(format, month);

        var id = ShowdownId.From(name);
        var p = await db.PokemonUsage.AsNoTracking().FirstOrDefaultAsync(x => x.StatsMonthId == sm.Id && x.PokemonId == id, ct);
        if (p is null) return Results.Problem($"No usage data for '{name}' in {format} {sm.Month}.", statusCode: 404);

        var window = Math.Clamp(days ?? 7, 1, 90);
        var games = await q.RecentGamesAsync(format, window, ct);
        var replay = TeamAnalytics.Pokemon(games, limit: 1000).FirstOrDefault(g => ShowdownId.From(g.Pokemon[0]) == id);

        return Results.Ok(new
        {
            pokemon = p.Pokemon,
            slug = ShowdownId.Slug(p.Pokemon),
            format,
            month = sm.Month,
            cutoff = sm.Cutoff,
            rank = p.Rank,
            usage = p.Usage,
            rawCount = p.RawCount,
            abilities = p.Abilities,
            items = p.Items,
            moves = p.Moves,
            teraTypes = p.TeraTypes,
            spreads = p.Spreads.Select(s => new { spread = s.Name, share = s.Share }),
            teammates = p.Teammates,
            counters = p.Counters,
            replays = new { days = window, games = replay?.Games ?? 0, winRate = replay?.WinRate, teamShare = replay?.Usage },
            export = ShowdownExport.MostCommonSet(ToStats(p)),
        });
    }

    private static async Task<IResult> MonthlyTrends(string format, int? months, int? cutoff, int? limit, MetaQueries q, TrackerDbContext db, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var latest = await q.ResolveMonthAsync(format, null, cutoff, ct);
        if (latest is null) return NoStats(format, null);
        var count = Math.Clamp(months ?? 3, 2, 24);

        var monthRows = await db.StatsMonths.AsNoTracking()
            .Where(s => s.Format == format && s.Cutoff == latest.Cutoff)
            .OrderByDescending(s => s.Month).Take(count)
            .Select(s => new { s.Id, s.Month })
            .ToListAsync(ct);
        var ids = monthRows.Select(m => m.Id).ToList();
        var usage = await db.PokemonUsage.AsNoTracking()
            .Where(p => ids.Contains(p.StatsMonthId))
            .Select(p => new { p.StatsMonthId, p.Pokemon, p.Usage })
            .ToListAsync(ct);

        var byMonth = monthRows.ToDictionary(
            m => m.Month,
            m => (IReadOnlyDictionary<string, double>)usage.Where(u => u.StatsMonthId == m.Id).ToDictionary(u => u.Pokemon, u => u.Usage));

        return Results.Ok(new { format, cutoff = latest.Cutoff, source = "smogon", report = Trends.Compare(byMonth, Math.Clamp(limit ?? 15, 1, 100)) });
    }

    private static async Task<IResult> WeeklyTrends(string format, int? weeks, int? limit, MetaQueries q, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var count = Math.Clamp(weeks ?? 4, 2, 26);
        // Whole ISO weeks (the current one is partial), so the first week isn't a sliver of a week.
        var games = await q.GamesSinceAsync(format, q.StartOfWeek(count - 1), ct);
        if (games.Count == 0) return NoReplays(format);

        var byWeek = games.GroupBy(g => Trends.WeekLabel(g.PlayedAt)).ToDictionary(
            w => w.Key,
            w => (IReadOnlyDictionary<string, double>)TeamAnalytics.Pokemon(w.ToList(), limit: 1000).ToDictionary(s => s.Pokemon[0], s => s.Usage));

        return Results.Ok(new
        {
            format,
            source = "replays",
            games = games.Count,
            weeks = byWeek.Keys.Order().Select(k => new { week = k, games = games.Count(g => Trends.WeekLabel(g.PlayedAt) == k) }),
            report = Trends.Compare(byWeek, Math.Clamp(limit ?? 15, 1, 100), minUsage: 0.02),
        });
    }

    private static async Task<IResult> Teams(string format, int? days, int? minGames, int? limit, MetaQueries q, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var window = Math.Clamp(days ?? 7, 1, 90);
        var games = await q.RecentGamesAsync(format, window, ct);
        var teams = TeamAnalytics.Teams(games, Math.Max(minGames ?? 20, 1), Math.Clamp(limit ?? 25, 1, 200));
        return Results.Ok(new { format, days = window, totalTeams = games.Count, teams = teams.Select(Group) });
    }

    private static async Task<IResult> Cores(string format, int? size, int? days, int? minGames, int? limit, MetaQueries q, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var k = size ?? 2;
        if (k is < 2 or > 3) return Results.Problem("size must be 2 or 3.", statusCode: 400);
        var window = Math.Clamp(days ?? 7, 1, 90);
        var games = await q.RecentGamesAsync(format, window, ct);
        var cores = TeamAnalytics.Cores(games, k, Math.Max(minGames ?? 10, 1), Math.Clamp(limit ?? 25, 1, 200));
        return Results.Ok(new { format, size = k, days = window, totalTeams = games.Count, cores = cores.Select(Group) });
    }

    private static async Task<IResult> ReplayUsage(string format, int? days, int? minGames, int? limit, MetaQueries q, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var window = Math.Clamp(days ?? 7, 1, 90);
        var games = await q.RecentGamesAsync(format, window, ct);
        var mons = TeamAnalytics.Pokemon(games, Math.Max(minGames ?? 1, 1), Math.Clamp(limit ?? 100, 1, 1000));
        return Results.Ok(new
        {
            format,
            days = window,
            totalTeams = games.Count,
            pokemon = mons.Select(m => new { pokemon = m.Pokemon[0], slug = ShowdownId.Slug(m.Pokemon[0]), m.Games, m.Wins, m.Losses, m.WinRate, usage = m.Usage }),
        });
    }

    /// <summary>GET /formats/gen9ou/export?team=Great Tusk,Kingambit,... -> Showdown paste of the most common sets.</summary>
    private static async Task<IResult> Export(string format, string team, string? month, int? cutoff, MetaQueries q, TrackerDbContext db, CancellationToken ct)
    {
        format = MetaQueries.Normalize(format);
        var sm = await q.ResolveMonthAsync(format, month, cutoff, ct);
        if (sm is null) return NoStats(format, month);

        var ids = team.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(ShowdownId.From).Take(6).ToList();
        var rows = await db.PokemonUsage.AsNoTracking().Where(p => p.StatsMonthId == sm.Id && ids.Contains(p.PokemonId)).ToListAsync(ct);
        var ordered = ids.Select(id => rows.FirstOrDefault(r => r.PokemonId == id)).ToList();

        var paste = string.Join(Environment.NewLine, ids.Zip(ordered, (id, row) =>
            row is null ? Names.Display(NameKind.Species, id) + Environment.NewLine : ShowdownExport.MostCommonSet(ToStats(row))));
        return Results.Text(paste, "text/plain");
    }

    private static object Group(GroupStats g) => new
    {
        pokemon = g.Pokemon,
        key = string.Join('|', g.Pokemon.Select(ShowdownId.From)),
        g.Games,
        g.Wins,
        g.Losses,
        g.WinRate,
        g.Usage,
    };

    private static PokemonStats ToStats(PokemonUsage p) =>
        new(p.Pokemon, p.Rank, p.Usage, p.RawCount, p.Abilities, p.Items, p.Moves, p.Spreads, p.TeraTypes, p.Teammates, p.Counters);

    private static IResult NoStats(string format, string? month) =>
        Results.Problem($"No Smogon stats imported for {format}{(month is null ? "" : " " + month)}.", statusCode: 404);

    private static IResult NoReplays(string format) =>
        Results.Problem($"No recent replays imported for {format}.", statusCode: 404);
}
