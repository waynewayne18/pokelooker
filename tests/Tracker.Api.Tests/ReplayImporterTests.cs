using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tracker.Core.Replays;
using Tracker.Data;
using Tracker.Ingest;
using Tracker.Ingest.Services;

namespace Tracker.Api.Tests;

public class ReplayImporterTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly TrackerDbContext _db;
    private readonly FakeReplays _source = new();

    public ReplayImporterTests()
    {
        _connection.Open();
        _db = new TrackerDbContext(new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
    }

    private ReplayImporter Importer() => new(_db, _source,
        Options.Create(new IngestOptions { MinReplayRating = 1500, MaxReplayAgeDays = 100000 }), NullLogger<ReplayImporter>.Instance);

    [Fact]
    public async Task ImportsOnlyRatedPublicReplaysWithFullTeams()
    {
        var summary = await Importer().ImportRecentAsync("gen9ou", CancellationToken.None);

        Assert.Equal(1, summary.Imported);
        Assert.Equal(1, summary.SkippedLowRating);
        Assert.Equal(["gen9ou-2400000003"], _source.Downloaded);
        var replay = await _db.Replays.Include(r => r.Teams).SingleAsync();
        Assert.Equal(1, replay.Winner);
        Assert.Equal(2, replay.Teams.Count);
        Assert.True(replay.Teams.Single(t => t.Side == 1).Won);
        Assert.Contains("Urshifu", replay.Teams.Single(t => t.Side == 2).Species);
    }

    [Fact]
    public async Task SecondRunStopsAtKnownReplays()
    {
        await Importer().ImportRecentAsync("gen9ou", CancellationToken.None);
        _source.Downloaded.Clear();
        _source.Searches = 0;

        var summary = await Importer().ImportRecentAsync("gen9ou", CancellationToken.None);
        Assert.Equal(0, summary.Imported);
        Assert.Empty(_source.Downloaded);
        Assert.Equal(1, _source.Searches);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class FakeReplays : IReplaySource
    {
        public List<string> Downloaded { get; } = [];
        public int Searches { get; set; }

        public Task<ReplaySearchPage> SearchAsync(string format, long? before, CancellationToken ct)
        {
            Searches++;
            return Task.FromResult(ReplaySearch.Parse(Read("search-gen9ou.json")));
        }

        public Task<string?> GetReplayAsync(string id, CancellationToken ct)
        {
            Downloaded.Add(id);
            var path = Path.Combine(AppContext.BaseDirectory, "Samples", $"replay-{id}.json");
            return Task.FromResult(File.Exists(path) ? File.ReadAllText(path) : null);
        }

        private static string Read(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", name));
    }
}
