using Tracker.Core.Replays;

namespace Tracker.Core.Tests;

public class ReplayParserTests
{
    [Fact]
    public void ParsesTeamsRatingsAndWinner()
    {
        var r = ReplayParser.Parse(Sample.Read("replay-gen9ou-2400000003.json"));
        Assert.Equal("gen9ou-2400000003", r.Id);
        Assert.Equal("gen9ou", r.Format);
        Assert.Equal(1903, r.Rating);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(1766170000), r.UploadTime);
        Assert.Equal("Alpha One", r.P1.Player);
        Assert.Equal(1903, r.P1.Rating);
        Assert.Equal(1877, r.P2.Rating);
        Assert.Equal(["Great Tusk", "Kingambit", "Dragapult", "Gholdengo", "Ogerpon-Wellspring", "Iron Valiant"], r.P1.Team);
        Assert.Equal(["Urshifu", "Corviknight", "Kingambit", "Great Tusk", "Raging Bolt", "Zamazenta"], r.P2.Team);
        Assert.Equal(1, r.Winner);
        Assert.True(r.HasFullTeams);
    }

    [Fact]
    public void HandlesTiesAndPartialTeams()
    {
        var r = ReplayParser.Parse(Sample.Read("replay-gen9ou-2400000004.json"));
        Assert.Null(r.Winner);
        Assert.False(r.HasFullTeams);
        Assert.Equal(1600, r.Rating); // falls back to the higher player rating
    }

    [Theory]
    [InlineData("Great Tusk, L100", "Great Tusk")]
    [InlineData("Kingambit, F", "Kingambit")]
    [InlineData("Urshifu-*, M", "Urshifu")]
    [InlineData("Iron Valiant, shiny", "Iron Valiant")]
    public void NormalizesTeamPreviewDetails(string details, string expected) =>
        Assert.Equal(expected, ReplayParser.NormalizeSpecies(details));

    [Fact]
    public void WinnerMatchesByIdWhenNameFormattingDiffers()
    {
        var log = "|player|p1|Some User|1|\n|player|p2|other|2|\n|win|someuser";
        Assert.Equal(1, ReplayParser.ParseLog("x", "gen9ou", DateTimeOffset.UnixEpoch, null, log).Winner);
    }

    [Fact]
    public void ParsesSearchPage()
    {
        var page = ReplaySearch.Parse(Sample.Read("search-gen9ou.json"));
        Assert.Equal(3, page.Entries.Count);
        Assert.False(page.HasMore);
        Assert.Null(page.NextBefore);
        Assert.Equal(1903, page.Entries[0].Rating);
        Assert.Null(page.Entries[2].Rating);
        Assert.True(page.Entries[2].Private);
    }

    [Fact]
    public void SearchPageWith51ResultsHasMore()
    {
        var items = Enumerable.Range(0, 51).Select(i => $$"""{"uploadtime":{{1000 - i}},"id":"gen9ou-{{i}}","format":"x","players":["a","b"],"rating":1500,"private":0}""");
        var page = ReplaySearch.Parse("[" + string.Join(",", items) + "]");
        Assert.True(page.HasMore);
        Assert.Equal(50, page.Entries.Count);
        Assert.Equal(951, page.NextBefore);
    }
}
