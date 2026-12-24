using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Tracker.Core;
using Tracker.Core.Stats;
using Tracker.Data;
using Tracker.Data.Entities;

namespace Tracker.Ingest.Services;

public enum ImportResult { Imported, AlreadyImported, NotPublished }

public class StatsImporter(TrackerDbContext db, IStatsSource source, IOptions<IngestOptions> options, ILogger<StatsImporter> logger)
{
    /// <summary>Imports the most recent <see cref="IngestOptions.StatsMonths"/> months for every configured format, skipping ones already imported with the current parser.</summary>
    public async Task RunScheduledAsync(CancellationToken ct)
    {
        var o = options.Value;
        var months = await source.GetMonthsAsync(ct);
        foreach (var month in months.TakeLast(o.StatsMonths))
            foreach (var format in o.FormatList)
                await ImportAsync(month, format, o.RatingCutoff, force: false, ct);
    }

    public async Task<ImportResult> ImportAsync(string month, string format, int cutoff, bool force, CancellationToken ct)
    {
        format = ShowdownId.From(format);
        var existing = await db.StatsMonths.FirstOrDefaultAsync(s => s.Format == format && s.Month == month && s.Cutoff == cutoff, ct);
        if (existing is not null && !force && existing.ParserVersion >= ChaosParser.Version)
        {
            logger.LogInformation("Stats {Format}-{Cutoff} {Month} already imported", format, cutoff, month);
            return ImportResult.AlreadyImported;
        }

        var json = await source.GetChaosAsync(month, format, cutoff, ct);
        if (json is null)
        {
            logger.LogWarning("No stats published for {Format}-{Cutoff} in {Month}", format, cutoff, month);
            return ImportResult.NotPublished;
        }

        var report = ChaosParser.Parse(json);
        await using var tx = await db.Database.BeginTransactionAsync(ct);
        if (existing is not null) db.StatsMonths.Remove(existing);

        db.StatsMonths.Add(new StatsMonth
        {
            Format = format,
            Month = month,
            Cutoff = cutoff,
            Battles = report.Battles,
            ImportedAt = DateTime.UtcNow,
            ParserVersion = ChaosParser.Version,
            Pokemon = report.Pokemon.Select(ToEntity).ToList(),
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        logger.LogInformation("Imported {Count} Pokémon for {Format}-{Cutoff} {Month}", report.Pokemon.Count, format, cutoff, month);
        return ImportResult.Imported;
    }

    private static PokemonUsage ToEntity(PokemonStats p) => new()
    {
        Pokemon = p.Name,
        PokemonId = ShowdownId.From(p.Name),
        Rank = p.Rank,
        Usage = p.Usage,
        RawCount = p.RawCount,
        Abilities = p.Abilities.ToList(),
        Items = p.Items.ToList(),
        Moves = p.Moves.ToList(),
        Spreads = p.Spreads.ToList(),
        TeraTypes = p.TeraTypes.ToList(),
        Teammates = p.Teammates.ToList(),
        Counters = p.Counters.ToList(),
    };
}
