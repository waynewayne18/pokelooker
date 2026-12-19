using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Tracker.Api.Tests;

public class EndpointTests(TrackerApiFactory factory) : IClassFixture<TrackerApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<JsonElement> Get(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.True(response.IsSuccessStatusCode, $"{url} -> {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task ListsFormats()
    {
        var json = await Get("/formats");
        var f = json.EnumerateArray().Single();
        Assert.Equal("gen9ou", f.GetProperty("format").GetString());
        Assert.Equal(["2026-11", "2026-10"], f.GetProperty("months").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal(7, f.GetProperty("replays").GetInt32());
    }

    [Fact]
    public async Task TopDefaultsToLatestMonthAndShowsChange()
    {
        var json = await Get("/formats/gen9ou/top?limit=2");
        Assert.Equal("2026-11", json.GetProperty("month").GetString());
        Assert.Equal("2026-10", json.GetProperty("previousMonth").GetString());
        var first = json.GetProperty("pokemon")[0];
        Assert.Equal("Great Tusk", first.GetProperty("pokemon").GetString());
        Assert.Equal("great-tusk", first.GetProperty("slug").GetString());
        Assert.Equal(0.31234 - 0.35, first.GetProperty("usageChange").GetDouble(), 4);
        Assert.Equal(2, json.GetProperty("pokemon").GetArrayLength());
    }

    [Fact]
    public async Task TopForOlderMonth()
    {
        var json = await Get("/formats/gen9ou/top?month=2026-10");
        Assert.Equal(3, json.GetProperty("pokemon").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("previousMonth").ValueKind);
    }

    [Fact]
    public async Task PokemonDetailMatchesReadmeShape()
    {
        var json = await Get("/formats/GEN9OU/pokemon/great-tusk");
        Assert.Equal("Great Tusk", json.GetProperty("pokemon").GetString());
        Assert.Equal("gen9ou", json.GetProperty("format").GetString());
        Assert.Equal("Protosynthesis", json.GetProperty("abilities")[0].GetProperty("name").GetString());
        Assert.Equal(0.41, json.GetProperty("items")[0].GetProperty("share").GetDouble());
        Assert.Equal("Headlong Rush", json.GetProperty("moves")[0].GetProperty("name").GetString());
        Assert.Equal("Jolly:0/252/4/0/0/252", json.GetProperty("spreads")[0].GetProperty("spread").GetString());
        Assert.Equal("Kingambit", json.GetProperty("teammates")[0].GetProperty("name").GetString());
        Assert.Equal("Corviknight", json.GetProperty("counters")[0].GetProperty("name").GetString());
        Assert.StartsWith("Great Tusk @ Booster Energy", json.GetProperty("export").GetString());

        var replays = json.GetProperty("replays");
        Assert.Equal(7, replays.GetProperty("days").GetInt32());
        Assert.Equal(7, replays.GetProperty("games").GetInt32()); // Tusk is on 7 of the 8 teams from the last week
    }

    [Fact]
    public async Task UnknownPokemonIs404()
    {
        var response = await _client.GetAsync("/formats/gen9ou/pokemon/missingno");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync("/formats/gen1ou/top")).StatusCode);
    }

    [Fact]
    public async Task MonthlyTrends()
    {
        var json = await Get("/formats/gen9ou/trends?months=3");
        var report = json.GetProperty("report");
        Assert.Equal("2026-10", report.GetProperty("fromPeriod").GetString());
        Assert.Equal("2026-11", report.GetProperty("toPeriod").GetString());
        Assert.Equal("Dragapult", report.GetProperty("risers")[0].GetProperty("pokemon").GetString());
        Assert.Equal("Corviknight", report.GetProperty("fallers")[0].GetProperty("pokemon").GetString());
    }

    [Fact]
    public async Task TeamsInWindowWithWinRates()
    {
        var json = await Get("/formats/gen9ou/teams?days=7&minGames=1");
        Assert.Equal(8, json.GetProperty("totalTeams").GetInt32());
        var top = json.GetProperty("teams")[0];
        Assert.Equal(4, top.GetProperty("games").GetInt32()); // team A
        Assert.Equal(3, top.GetProperty("wins").GetInt32());
        Assert.Equal(0.75, top.GetProperty("winRate").GetDouble());
        Assert.Contains("Iron Valiant", top.GetProperty("pokemon").EnumerateArray().Select(p => p.GetString()));
    }

    [Fact]
    public async Task TeamsRespectMinGames()
    {
        var json = await Get("/formats/gen9ou/teams?days=7&minGames=20");
        Assert.Equal(0, json.GetProperty("teams").GetArrayLength());
    }

    [Fact]
    public async Task Cores()
    {
        var json = await Get("/formats/gen9ou/cores?size=2&days=7&minGames=1");
        var top = json.GetProperty("cores")[0];
        Assert.Equal(["Great Tusk", "Kingambit"], top.GetProperty("pokemon").EnumerateArray().Select(p => p.GetString()));
        Assert.Equal(7, top.GetProperty("games").GetInt32());

        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync("/formats/gen9ou/cores?size=5")).StatusCode);
        var trios = await Get("/formats/gen9ou/cores?size=3&days=30&minGames=1");
        Assert.Equal(3, trios.GetProperty("cores")[0].GetProperty("pokemon").GetArrayLength());
    }

    [Fact]
    public async Task WeeklyTrendsFromReplays()
    {
        var json = await Get("/formats/gen9ou/trends/weekly?weeks=2");
        Assert.Equal("replays", json.GetProperty("source").GetString());
        Assert.Equal(12, json.GetProperty("games").GetInt32());
        var risers = json.GetProperty("report").GetProperty("risers").EnumerateArray().Select(r => r.GetProperty("pokemon").GetString()).ToList();
        Assert.Contains("Great Tusk", risers);
    }

    [Fact]
    public async Task ReplayUsage()
    {
        var json = await Get("/formats/gen9ou/replay-usage?days=7");
        var king = json.GetProperty("pokemon").EnumerateArray().First(p => p.GetProperty("pokemon").GetString() == "Kingambit");
        Assert.Equal(8, king.GetProperty("games").GetInt32());
        Assert.Equal(1.0, king.GetProperty("usage").GetDouble());
    }

    [Fact]
    public async Task ExportsTeamPaste()
    {
        var response = await _client.GetAsync("/formats/gen9ou/export?team=Great Tusk,kingambit,Pecharunt");
        var text = await response.Content.ReadAsStringAsync();
        Assert.Equal("text/plain", response.Content.Headers.ContentType?.MediaType);
        Assert.StartsWith("Great Tusk @ Booster Energy", text);
        Assert.Contains("Kingambit @ Leftovers", text);
        Assert.Contains("Pecharunt", text);
    }
}
