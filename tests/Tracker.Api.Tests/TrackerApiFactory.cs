using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Tracker.Core.Replays;
using Tracker.Data;
using Tracker.Data.Entities;
using Tracker.Ingest;
using Tracker.Ingest.Services;

namespace Tracker.Api.Tests;

/// <summary>Runs the API against an in-memory SQLite database seeded from the sample files.</summary>
public class TrackerApiFactory : WebApplicationFactory<Program>
{
    public static readonly DateTimeOffset Now = new(2026, 12, 19, 12, 0, 0, TimeSpan.Zero);
    private readonly SqliteConnection _connection = new("DataSource=:memory:");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("Database:MigrateOnStartup", "false");
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<TrackerDbContext>>();
            // EF Core 9+ keeps the provider setup in this service, so it has to go as well.
            services.RemoveAll<IDbContextOptionsConfiguration<TrackerDbContext>>();
            services.RemoveAll<TrackerDbContext>();
            _connection.Open();
            services.AddDbContext<TrackerDbContext>(o => o.UseSqlite(_connection));
            services.RemoveAll<TimeProvider>();
            services.AddSingleton<TimeProvider>(new FixedTime(Now));
        });
    }

    protected override void ConfigureClient(HttpClient client)
    {
        base.ConfigureClient(client);
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrackerDbContext>();
        if (db.Database.EnsureCreated()) Seed(db).GetAwaiter().GetResult();
    }

    private static async Task Seed(TrackerDbContext db)
    {
        // November from the real-format sample file, through the same importer the ingest job uses.
        var importer = new StatsImporter(db, new SampleStats(), Options.Create(new IngestOptions()), NullLogger<StatsImporter>.Instance);
        await importer.ImportAsync("2026-11", "gen9ou", 1825, force: false, CancellationToken.None);

        // A smaller October so trends and month-on-month changes have something to compare.
        db.StatsMonths.Add(new StatsMonth
        {
            Format = "gen9ou", Month = "2026-10", Cutoff = 1825, Battles = 39000, ImportedAt = DateTime.UtcNow,
            Pokemon =
            [
                new() { Pokemon = "Great Tusk", PokemonId = "greattusk", Rank = 1, Usage = 0.35 },
                new() { Pokemon = "Kingambit", PokemonId = "kingambit", Rank = 2, Usage = 0.25 },
                new() { Pokemon = "Corviknight", PokemonId = "corviknight", Rank = 3, Usage = 0.15 },
            ],
        });

        string[] a = ["Great Tusk", "Kingambit", "Dragapult", "Gholdengo", "Corviknight", "Iron Valiant"];
        string[] b = ["Great Tusk", "Kingambit", "Raging Bolt", "Zamazenta", "Darkrai", "Slowking-Galar"];
        string[] c = ["Gliscor", "Kingambit", "Dragapult", "Raging Bolt", "Iron Moth", "Samurott-Hisui"];
        var n = 0;
        void Game(string[] p1, string[] p2, int winner, double daysAgo) =>
            db.Replays.Add(ReplayImporter.ToEntity(new ParsedReplay(
                $"gen9ou-{++n}", "gen9ou", Now.AddDays(-daysAgo), 1800,
                new ReplaySide(1, $"p{n}a", 1800, p1), new ReplaySide(2, $"p{n}b", 1790, p2), winner)));

        Game(a, b, 1, 1);
        Game(a, b, 1, 2);
        Game(b, a, 2, 3);
        Game(a, c, 2, 4);
        Game(c, b, 1, 10);   // last week
        Game(c, a, 1, 12);   // last week
        Game(c, b, 1, 40);   // outside every default window
        await db.SaveChangesAsync();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        _connection.Dispose();
    }

    private sealed class SampleStats : IStatsSource
    {
        public Task<IReadOnlyList<string>> GetMonthsAsync(CancellationToken ct) => Task.FromResult<IReadOnlyList<string>>(["2026-11"]);
        public Task<string?> GetChaosAsync(string month, string format, int cutoff, CancellationToken ct) =>
            Task.FromResult<string?>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "gen9ou-1825.json")));
    }

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
