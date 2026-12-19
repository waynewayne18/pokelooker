using Tracker.Core.Analytics;
using Tracker.Core.Export;
using Tracker.Core.Stats;

namespace Tracker.Core.Tests;

public class AnalyticsTests
{
    private static readonly string[] TeamA = ["Great Tusk", "Kingambit", "Dragapult", "Gholdengo", "Corviknight", "Iron Valiant"];
    private static readonly string[] TeamB = ["Great Tusk", "Kingambit", "Raging Bolt", "Zamazenta", "Darkrai", "Slowking-Galar"];

    private static readonly TeamGame[] Games =
    [
        new(TeamA, true, DateTimeOffset.UnixEpoch),
        new(TeamA.Reverse().ToArray(), false, DateTimeOffset.UnixEpoch),
        new(TeamA, true, DateTimeOffset.UnixEpoch),
        new(TeamB, false, DateTimeOffset.UnixEpoch),
        new(TeamB, null, DateTimeOffset.UnixEpoch),
    ];

    [Fact]
    public void GroupsIdenticalTeamsRegardlessOfOrder()
    {
        var teams = TeamAnalytics.Teams(Games);
        Assert.Equal(2, teams.Count);
        Assert.Equal(3, teams[0].Games);
        Assert.Equal(2, teams[0].Wins);
        Assert.Equal(0.6667, teams[0].WinRate);
        Assert.Equal(0.6, teams[0].Usage);
        Assert.Equal(TeamAnalytics.TeamKey(TeamA), TeamAnalytics.TeamKey(TeamA.Reverse()));
    }

    [Fact]
    public void TiesAreExcludedFromWinRate()
    {
        var teamB = TeamAnalytics.Teams(Games)[1];
        Assert.Equal(2, teamB.Games);
        Assert.Equal(0, teamB.Wins);
        Assert.Equal(1, teamB.Losses);
        Assert.Equal(0, teamB.WinRate);
    }

    [Fact]
    public void CountsPairs()
    {
        var cores = TeamAnalytics.Cores(Games, 2);
        Assert.Equal(["Great Tusk", "Kingambit"], cores[0].Pokemon);
        Assert.Equal(5, cores[0].Games);
        Assert.Equal(15 * 5, TeamAnalytics.Cores(Games, 2, limit: 1000).Sum(c => c.Games));
    }

    [Fact]
    public void MinGamesFilters()
    {
        Assert.All(TeamAnalytics.Cores(Games, 3, minGames: 3), c => Assert.True(c.Games >= 3));
        Assert.Equal(20, TeamAnalytics.Cores([Games[0]], 3, limit: 100).Count); // C(6,3)
    }

    [Fact]
    public void PokemonWinRates()
    {
        var mons = TeamAnalytics.Pokemon(Games);
        var tusk = mons.Single(m => m.Pokemon[0] == "Great Tusk");
        Assert.Equal(5, tusk.Games);
        Assert.Equal(1.0, tusk.Usage);
        Assert.Equal(0.5, tusk.WinRate);
    }

    [Fact]
    public void TrendsFindRisersAndFallers()
    {
        var usage = new Dictionary<string, IReadOnlyDictionary<string, double>>
        {
            ["2026-09"] = new Dictionary<string, double> { ["Great Tusk"] = 0.30, ["Kingambit"] = 0.20 },
            ["2026-10"] = new Dictionary<string, double> { ["Great Tusk"] = 0.25, ["Kingambit"] = 0.22, ["Darkrai"] = 0.05 },
            ["2026-11"] = new Dictionary<string, double> { ["Great Tusk"] = 0.20, ["Kingambit"] = 0.28, ["Darkrai"] = 0.10 },
        };
        var report = Trends.Compare(usage);
        Assert.Equal("2026-09", report.FromPeriod);
        Assert.Equal("2026-11", report.ToPeriod);
        Assert.Equal("Darkrai", report.Risers[0].Pokemon);
        Assert.Equal(0.10, report.Risers[0].Change, 5);
        Assert.Equal("Great Tusk", report.Fallers.Single().Pokemon);
        Assert.Equal(3, report.Risers[0].Series.Count);
        Assert.Equal(0, report.Risers[0].Series[0].Usage);
    }

    [Fact]
    public void WeekLabelIsIso()
    {
        Assert.Equal("2026-W51", Trends.WeekLabel(new DateTimeOffset(2026, 12, 19, 0, 0, 0, TimeSpan.Zero)));
        Assert.Equal("2026-W53", Trends.WeekLabel(new DateTimeOffset(2027, 1, 1, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void ExportsMostCommonSet()
    {
        var tusk = ChaosParser.Parse(Sample.Read("gen9ou-1825.json")).Pokemon[0];
        var paste = ShowdownExport.MostCommonSet(tusk);
        Assert.Equal("""
            Great Tusk @ Booster Energy
            Ability: Protosynthesis
            Tera Type: Steel
            EVs: 252 Atk / 4 Def / 252 Spe
            Jolly Nature
            - Headlong Rush
            - Rapid Spin
            - Knock Off
            - Ice Spinner

            """.ReplaceLineEndings(), paste);
    }

    [Theory]
    [InlineData("Great Tusk", "greattusk", "great-tusk")]
    [InlineData("Ogerpon-Wellspring", "ogerponwellspring", "ogerpon-wellspring")]
    [InlineData("Farfetch’d", "farfetchd", "farfetchd")]
    public void Ids(string name, string id, string slug)
    {
        Assert.Equal(id, ShowdownId.From(name));
        Assert.Equal(slug, ShowdownId.Slug(name));
    }
}
