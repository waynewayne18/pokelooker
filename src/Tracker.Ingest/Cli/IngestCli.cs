using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Tracker.Data;
using Tracker.Ingest.Services;

namespace Tracker.Ingest.Cli;

public static class IngestCli
{
    private static readonly string[] Commands = ["stats", "replays", "migrate", "help"];

    public static bool IsCommand(string arg) => Commands.Contains(arg, StringComparer.OrdinalIgnoreCase);

    public static async Task<int> RunAsync(IServiceProvider root, string[] args)
    {
        using var scope = root.CreateScope();
        var sp = scope.ServiceProvider;
        var opts = sp.GetRequiredService<IOptions<IngestOptions>>().Value;
        var flags = ParseFlags(args.Skip(1).ToArray());
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };
        var ct = cts.Token;

        switch (args[0].ToLowerInvariant())
        {
            case "migrate":
                await sp.GetRequiredService<TrackerDbContext>().Database.MigrateAsync(ct);
                Console.WriteLine("Database is up to date.");
                return 0;

            case "stats":
            {
                var importer = sp.GetRequiredService<StatsImporter>();
                var source = sp.GetRequiredService<IStatsSource>();
                var formats = flags.TryGetValue("format", out var f) ? f.Split(',') : opts.FormatList.ToArray();
                var cutoff = flags.TryGetValue("cutoff", out var c) ? int.Parse(c) : opts.RatingCutoff;
                var force = flags.ContainsKey("force");

                IEnumerable<string> months;
                if (flags.TryGetValue("month", out var m)) months = [m];
                else
                {
                    var count = flags.TryGetValue("months", out var n) ? int.Parse(n) : 1;
                    months = (await source.GetMonthsAsync(ct)).TakeLast(count);
                }

                foreach (var month in months)
                    foreach (var format in formats)
                        Console.WriteLine($"{format}-{cutoff} {month}: {await importer.ImportAsync(month, format, cutoff, force, ct)}");
                return 0;
            }

            case "replays":
            {
                var importer = sp.GetRequiredService<ReplayImporter>();
                var formats = flags.TryGetValue("format", out var f) ? f.Split(',') : opts.FormatList.ToArray();
                int? pages = flags.TryGetValue("pages", out var p) ? int.Parse(p) : null;
                int? minRating = flags.TryGetValue("min-rating", out var r) ? int.Parse(r) : null;
                foreach (var format in formats)
                    Console.WriteLine(await importer.ImportRecentAsync(format, ct, pages, minRating));
                return 0;
            }

            default:
                Console.WriteLine("""
                    Usage:
                      migrate                                   Apply database migrations
                      stats   [--month 2026-11 | --months 3] [--format gen9ou] [--cutoff 1825] [--force]
                      replays [--format gen9ou] [--pages 10] [--min-rating 1500]
                    Without a command the app starts as an Azure Functions worker.
                    """);
                return 0;
        }
    }

    private static Dictionary<string, string> ParseFlags(string[] args)
    {
        var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < args.Length; i++)
        {
            if (!args[i].StartsWith("--")) continue;
            var key = args[i][2..];
            var value = i + 1 < args.Length && !args[i + 1].StartsWith("--") ? args[++i] : "true";
            result[key] = value;
        }
        return result;
    }
}
