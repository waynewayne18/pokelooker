using Microsoft.Extensions.Options;
using Tracker.Core.Stats;

namespace Tracker.Ingest.Services;

public interface IStatsSource
{
    Task<IReadOnlyList<string>> GetMonthsAsync(CancellationToken ct);
    /// <returns>The chaos JSON, or null if that format/cutoff isn't published for the month.</returns>
    Task<string?> GetChaosAsync(string month, string format, int cutoff, CancellationToken ct);
}

public class SmogonStatsClient(PoliteHttp http, IOptions<IngestOptions> options) : IStatsSource
{
    private readonly Uri _base = new(options.Value.StatsBaseUrl.TrimEnd('/') + "/");

    public async Task<IReadOnlyList<string>> GetMonthsAsync(CancellationToken ct)
    {
        var html = await http.GetStringAsync(_base, cache: false, ct) ?? "";
        return StatsIndex.ParseMonths(html);
    }

    public Task<string?> GetChaosAsync(string month, string format, int cutoff, CancellationToken ct) =>
        // Published months never change, so cache them on disk forever.
        http.GetStringAsync(new Uri(_base, StatsIndex.ChaosPath(month, format, cutoff)), cache: true, ct);
}
