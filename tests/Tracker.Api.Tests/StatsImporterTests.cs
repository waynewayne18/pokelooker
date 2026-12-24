using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tracker.Core.Stats;
using Tracker.Data;
using Tracker.Ingest;
using Tracker.Ingest.Services;

namespace Tracker.Api.Tests;

public class StatsImporterTests : IDisposable
{
    private readonly SqliteConnection _connection = new("DataSource=:memory:");
    private readonly TrackerDbContext _db;
    private readonly SampleSource _source = new();

    public StatsImporterTests()
    {
        _connection.Open();
        _db = new TrackerDbContext(new DbContextOptionsBuilder<TrackerDbContext>().UseSqlite(_connection).Options);
        _db.Database.EnsureCreated();
    }

    private Task<ImportResult> Import() =>
        new StatsImporter(_db, _source, Options.Create(new IngestOptions()), NullLogger<StatsImporter>.Instance)
            .ImportAsync("2026-11", "gen9ou", 1825, force: false, CancellationToken.None);

    [Fact]
    public async Task SkipsMonthsImportedWithTheCurrentParser()
    {
        Assert.Equal(ImportResult.Imported, await Import());
        Assert.Equal(ImportResult.AlreadyImported, await Import());
        Assert.Equal(1, _source.Downloads);
    }

    [Fact]
    public async Task ReplacesMonthsImportedWithAnOlderParser()
    {
        await Import();
        (await _db.StatsMonths.SingleAsync()).ParserVersion = ChaosParser.Version - 1;
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        Assert.Equal(ImportResult.Imported, await Import());

        _db.ChangeTracker.Clear();
        var month = await _db.StatsMonths.Include(m => m.Pokemon).SingleAsync();
        Assert.Equal(ChaosParser.Version, month.ParserVersion);
        Assert.Equal(4, month.Pokemon.Count);
        Assert.Equal(4, await _db.PokemonUsage.CountAsync());
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    private sealed class SampleSource : IStatsSource
    {
        public int Downloads { get; private set; }

        public Task<IReadOnlyList<string>> GetMonthsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(["2026-11"]);

        public Task<string?> GetChaosAsync(string month, string format, int cutoff, CancellationToken ct)
        {
            Downloads++;
            return Task.FromResult<string?>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "gen9ou-1825.json")));
        }
    }
}
