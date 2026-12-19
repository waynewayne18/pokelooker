using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using Tracker.Ingest.Services;

namespace Tracker.Ingest.Functions;

public class IngestFunctions(StatsImporter stats, ReplayImporter replays, ILogger<IngestFunctions> logger)
{
    /// <summary>
    /// Checks Smogon's stats index once a day (one small request) and only downloads a chaos file
    /// when a month/format isn't in the database yet, so in practice it downloads once a month.
    /// </summary>
    [Function("StatsIngest")]
    public async Task StatsIngest([TimerTrigger("%Ingest:StatsSchedule%")] TimerInfo timer, CancellationToken ct)
    {
        logger.LogInformation("StatsIngest starting");
        await stats.RunScheduledAsync(ct);
    }

    [Function("ReplayIngest")]
    public async Task ReplayIngest([TimerTrigger("%Ingest:ReplaySchedule%")] TimerInfo timer, CancellationToken ct)
    {
        logger.LogInformation("ReplayIngest starting");
        await replays.RunScheduledAsync(ct);
    }
}
