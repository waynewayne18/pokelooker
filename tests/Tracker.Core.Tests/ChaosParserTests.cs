using Tracker.Core.Stats;

namespace Tracker.Core.Tests;

public class ChaosParserTests
{
    private readonly ChaosReport _report = ChaosParser.Parse(Sample.Read("gen9ou-1825.json"));

    [Fact]
    public void ReadsHeader()
    {
        Assert.Equal("gen9ou", _report.Format);
        Assert.Equal(1825, _report.Cutoff);
        Assert.Equal(41234, _report.Battles);
    }

    [Fact]
    public void RanksByUsage()
    {
        Assert.Equal(["Great Tusk", "Kingambit", "Dragapult", "Fakemon"], _report.Pokemon.Select(p => p.Name));
        Assert.Equal([1, 2, 3, 4], _report.Pokemon.Select(p => p.Rank));
    }

    [Fact]
    public void ConvertsWeightsToSharesWithDisplayNames()
    {
        var tusk = _report.Pokemon[0];
        Assert.Equal(new NamedShare("Protosynthesis", 1.0), tusk.Abilities.Single());
        Assert.Equal(new NamedShare("Booster Energy", 0.41), tusk.Items[0]);
        Assert.Equal(new NamedShare("Headlong Rush", 0.88), tusk.Moves[0]);
        Assert.Equal(new NamedShare("Steel", 0.27), tusk.TeraTypes[0]);
        Assert.Equal(new NamedShare("Jolly:0/252/4/0/0/252", 0.19), tusk.Spreads[0]);
        Assert.Equal(new NamedShare("Kingambit", 0.34), tusk.Teammates[0]);
    }

    [Fact]
    public void DropsEmptyMoveSlotAndNoTera()
    {
        var tusk = _report.Pokemon[0];
        Assert.DoesNotContain(tusk.Moves, m => m.Name == "");
        Assert.DoesNotContain(tusk.TeraTypes, t => t.Name == "Nothing");
        Assert.Contains(tusk.Items, i => i.Name == "Nothing");
    }

    [Fact]
    public void ScoresCountersConservatively()
    {
        var counters = _report.Pokemon[0].Counters;
        Assert.Equal("Corviknight", counters[0].Name);
        Assert.Equal(0.70 - 4 * 0.02, counters[0].Score, 5);
        Assert.Equal(520, counters[0].Matchups);
    }

    [Fact]
    public void ReadsCountersWrittenAsArrays()
    {
        var counter = _report.Pokemon.Single(p => p.Name == "Kingambit").Counters.Single();
        Assert.Equal(new Counter("Great Tusk", 0.52, 700), counter);
    }

    [Fact]
    public void KeepsUnknownNamesReadable()
    {
        var fake = _report.Pokemon.Single(p => p.Name == "Fakemon");
        Assert.Equal("Madeupability", fake.Abilities.Single().Name);
    }

    [Fact]
    public void LimitsEntries()
    {
        var report = ChaosParser.Parse(Sample.Read("gen9ou-1825.json"), maxEntries: 2);
        Assert.Equal(2, report.Pokemon[0].Moves.Count);
    }

    [Fact]
    public void ParsesMonthIndex()
    {
        var months = StatsIndex.ParseMonths(Sample.Read("stats-index.html"));
        Assert.Equal(["2014-11", "2026-09", "2026-10", "2026-11"], months);
        Assert.Equal("2026-11/chaos/gen9ou-1825.json", StatsIndex.ChaosPath("2026-11", "gen9ou", 1825));
    }
}
