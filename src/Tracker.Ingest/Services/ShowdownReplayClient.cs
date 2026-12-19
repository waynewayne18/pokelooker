using Microsoft.Extensions.Options;
using Tracker.Core.Replays;

namespace Tracker.Ingest.Services;

public interface IReplaySource
{
    Task<ReplaySearchPage> SearchAsync(string format, long? before, CancellationToken ct);
    /// <returns>The replay JSON, or null if it no longer exists.</returns>
    Task<string?> GetReplayAsync(string id, CancellationToken ct);
}

public class ShowdownReplayClient(PoliteHttp http, IOptions<IngestOptions> options) : IReplaySource
{
    private readonly Uri _base = new(options.Value.ReplayBaseUrl.TrimEnd('/') + "/");

    public async Task<ReplaySearchPage> SearchAsync(string format, long? before, CancellationToken ct)
    {
        var query = $"search.json?format={Uri.EscapeDataString(format)}" + (before is { } b ? $"&before={b}" : "");
        var json = await http.GetStringAsync(new Uri(_base, query), cache: false, ct);
        return json is null ? new ReplaySearchPage([], false) : ReplaySearch.Parse(json);
    }

    public Task<string?> GetReplayAsync(string id, CancellationToken ct) =>
        http.GetStringAsync(new Uri(_base, Uri.EscapeDataString(id) + ".json"), cache: true, ct);
}
